import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import '../../core/local_store.dart';
import '../sync/sync_controller.dart';
import '../sync/sync_models.dart';
import 'capture_models.dart';
import 'person_draft.dart';

/// Report detail with an offline copy, and queued section saves.
class CaptureRepository {
  CaptureRepository(this._dio, this._store);
  final Dio _dio;
  final LocalStore _store;

  /// Server detail (cached). Offline, or for a report the server doesn't know yet: the local copy.
  Future<Map<String, dynamic>> getRaw(String id) async {
    try {
      final res = await _dio.get('/api/crash-reports/$id');
      final raw = Map<String, dynamic>.from(res.data as Map);
      await _store.put('report.$id', raw);
      return raw;
    } catch (e) {
      final err = ApiException.from(e);
      final cached = _store.get<Map<String, dynamic>>('report.$id');
      if (cached != null && (err.statusCode == null || err.statusCode == 404)) {
        return Map<String, dynamic>.from(cached);
      }
      throw err;
    }
  }

  /// Any section (A, C–G) through the outbox. [body] is the API request for PUT /section-x.
  Future<void> queueSection(SyncController sync, String reportId, String section, String title, Map<String, dynamic> body) {
    return sync.enqueue(SyncJob(
      id: newGuid(),
      kind: JobKind.saveSection,
      reportId: reportId,
      createdAt: DateTime.now(),
      payload: {'section': section, 'title': title, 'body': body},
    ));
  }

  /// Saves Section B through the outbox: instant on the phone, synced when possible.
  Future<void> queueVehicles(SyncController sync, String reportId, List<VehicleDraft> vehicles) {
    return sync.enqueue(SyncJob(
      id: newGuid(),
      kind: JobKind.saveSectionB,
      reportId: reportId,
      createdAt: DateTime.now(),
      payload: {'vehicles': [for (final v in vehicles) v.toRequest()]},
    ));
  }
}

final captureRepositoryProvider = Provider<CaptureRepository>(
  (ref) => CaptureRepository(ref.watch(dioProvider), ref.watch(localStoreProvider)),
);

/// Detail as the officer should see it: server/offline copy with queued edits laid on top.
final reportDetailProvider = FutureProvider.autoDispose.family<ReportDetail, String>((ref, id) async {
  final raw = await ref.watch(captureRepositoryProvider).getRaw(id);
  final jobs = ref.read(syncProvider).jobs.where((j) => j.reportId == id).toList();

  void markSaved(String letter) {
    raw['sectionProgress'] = [
      ...((raw['sectionProgress'] as List?) ?? const []).where((s) => (s as Map)['section'] != letter),
      {'section': letter, 'isSaved': true},
    ];
  }

  // Lay queued (unsynced) section saves over the server copy, so the officer sees their latest edits.
  for (final j in jobs) {
    final letter = j.section;
    if (letter == null) continue;
    final body = j.kind == JobKind.saveSectionB ? j.payload : Map<String, dynamic>.from(j.payload['body'] as Map);
    switch (letter) {
      case 'A':
        raw['location'] = {...(raw['location'] as Map? ?? const {}), ...body};
      case 'B':
        raw['vehicles'] = body['vehicles'];
      case 'C':
      case 'E':
        final pedestrians = letter == 'E';
        raw['persons'] = [
          ...((raw['persons'] as List?) ?? const [])
              .where((p) => PersonKind.parse((p as Map)['role']).isPedestrianSide != pedestrians),
          ...(body['persons'] as List? ?? const []),
        ];
      case 'D':
        raw['environment'] = {
          ...(raw['environment'] as Map? ?? const {}),
          ...body,
          'weatherConditions': [for (final w in (body['weatherCodes'] as List? ?? const [])) {'weatherCode': w}],
        };
      case 'F':
        raw['contributoryFactors'] = body['factors'];
        raw['witnesses'] = body['witnesses'];
      case 'G':
        raw['officialReview'] = {...(raw['officialReview'] as Map? ?? const {}), ...body};
    }
    markSaved(letter);
  }
  return ReportDetail.fromJson(raw);
});
