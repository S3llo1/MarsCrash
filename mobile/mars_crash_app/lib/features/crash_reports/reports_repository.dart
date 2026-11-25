import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import '../../core/local_store.dart';
import '../sync/sync_controller.dart';
import '../sync/sync_models.dart';
import 'report_models.dart';

/// All /api/crash-reports list/create calls live here.
class ReportsRepository {
  ReportsRepository(this._dio, this._store);
  final Dio _dio;
  final LocalStore _store;

  /// Server list, cached for offline use. Offline: the last copy.
  Future<List<CrashReportSummary>> list() async {
    List<dynamic> raw;
    try {
      // Paged API: the phone keeps the newest 50 (pageSize 15, 25 or 50 is what the web offers).
      final res = await _dio.get('/api/crash-reports', queryParameters: {'page': 1, 'pageSize': 50});
      final data = res.data;
      raw = data is Map ? (data['items'] as List? ?? const []) : data as List;
      await _store.put('reports.list', raw);
    } catch (e) {
      final err = ApiException.from(e);
      final cached = _store.get<List<dynamic>>('reports.list');
      if (err.statusCode != null || cached == null) throw err;
      raw = cached;
    }
    return raw.map((e) => CrashReportSummary.fromJson(Map<String, dynamic>.from(e as Map))).toList();
  }

  /// Queues POST /api/crash-reports with an id made on the phone (ClientReportId),
  /// so the report exists locally at once and a retried create can't duplicate it.
  /// Returns that id.
  Future<String> createQueued(
    SyncController sync, {
    required int provinceId,
    String? districtId,
    String? stationId,
    String? suggestedStationId,
    String? paperBookBarcode,
  }) async {
    final id = newGuid();
    final book = (paperBookBarcode ?? '').trim().isEmpty ? null : paperBookBarcode!.trim().toUpperCase();
    final now = DateTime.now();

    // Offline copy so the capture screen can open before the server knows the report.
    await _store.put('report.$id', {
      'id': id,
      'marsId': '',
      'status': 'New',
      'paperBookBarcode': book,
      'sectionProgress': const [],
      'vehicles': const [],
      'attachments': const [],
    });

    await sync.enqueue(SyncJob(
      id: newGuid(),
      kind: JobKind.createReport,
      reportId: id,
      createdAt: now,
      payload: {
        'clientReportId': id,
        'provinceId': provinceId,
        'districtId': districtId,
        'occurredAtStationId': stationId,
        'reportedAtOfficeId': stationId,
        'suggestedStationId': suggestedStationId,
        'paperBookBarcode': book,
      },
    ));
    return id;
  }
}

final reportsRepositoryProvider = Provider<ReportsRepository>(
  (ref) => ReportsRepository(ref.watch(dioProvider), ref.watch(localStoreProvider)),
);

/// What the server (or the offline copy) says. Refresh this one to refetch.
final serverReportsProvider = FutureProvider.autoDispose<List<CrashReportSummary>>(
  (ref) => ref.watch(reportsRepositoryProvider).list(),
);

/// Server list + reports created offline, with queued changes flagged.
final reportsProvider = FutureProvider.autoDispose<List<CrashReportSummary>>((ref) async {
  final server = await ref.watch(serverReportsProvider.future);
  final jobs = ref.watch(syncProvider.select((s) => s.jobs));
  final serverIds = {for (final r in server) r.id};
  final queuedIds = {for (final j in jobs) j.reportId};

  final local = [
    for (final j in jobs)
      if (j.kind == JobKind.createReport && !serverIds.contains(j.reportId))
        CrashReportSummary(
          id: j.reportId,
          marsId: '',
          paperBookBarcode: j.payload['paperBookBarcode'] as String?,
          status: ReportStatus.newDraft,
          createdAt: j.createdAt,
          updatedAt: j.createdAt,
          expiresAt: null,
          savedSections: jobs.where((x) => x.reportId == j.reportId && x.section != null).length,
          totalSections: 7,
          pendingSync: true,
          localOnly: true,
        ),
  ];

  return [
    ...local,
    for (final r in server) queuedIds.contains(r.id) ? r.withPendingSync() : r,
  ];
});

class ReportFilter extends Notifier<ReportGroup> {
  @override
  ReportGroup build() => ReportGroup.all;
  void set(ReportGroup group) => state = group;
}

final reportFilterProvider = NotifierProvider<ReportFilter, ReportGroup>(ReportFilter.new);
