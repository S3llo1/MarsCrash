import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import 'report_models.dart';

/// All /api/crash-reports list/create calls live here.
class ReportsRepository {
  ReportsRepository(this._dio);
  final Dio _dio;

  Future<List<CrashReportSummary>> list() async {
    try {
      final res = await _dio.get('/api/crash-reports');
      return (res.data as List)
          .map((e) => CrashReportSummary.fromJson(e as Map<String, dynamic>))
          .toList();
    } catch (e) {
      throw ApiException.from(e);
    }
  }

  /// POST /api/crash-reports. Returns the new report's id.
  Future<String> create({
    required int provinceId,
    String? districtId,
    String? stationId,
    String? paperBookBarcode,
  }) async {
    try {
      final res = await _dio.post('/api/crash-reports', data: {
        'provinceId': provinceId,
        'districtId': districtId,
        'occurredAtStationId': stationId,
        'reportedAtOfficeId': stationId,
        'paperBookBarcode': (paperBookBarcode ?? '').trim().isEmpty ? null : paperBookBarcode!.trim().toUpperCase(),
      });
      return (res.data as Map<String, dynamic>)['id'].toString();
    } catch (e) {
      throw ApiException.from(e);
    }
  }
}

final reportsRepositoryProvider = Provider<ReportsRepository>(
  (ref) => ReportsRepository(ref.watch(dioProvider)),
);

final reportsProvider = FutureProvider.autoDispose<List<CrashReportSummary>>(
  (ref) => ref.watch(reportsRepositoryProvider).list(),
);

class ReportFilter extends Notifier<ReportGroup> {
  @override
  ReportGroup build() => ReportGroup.all;
  void set(ReportGroup group) => state = group;
}

final reportFilterProvider = NotifierProvider<ReportFilter, ReportGroup>(ReportFilter.new);
