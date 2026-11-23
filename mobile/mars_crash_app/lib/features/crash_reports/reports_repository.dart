import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import 'report_models.dart';

/// All /api/crash-reports HTTP calls live here.
class ReportsRepository {
  ReportsRepository(this._dio);
  final Dio _dio;

  Future<List<CrashReportSummary>> list({ReportStatus? status}) async {
    try {
      final res = await _dio.get(
        '/api/crash-reports',
        queryParameters: status == null ? null : {'status': status.apiName},
      );
      return (res.data as List)
          .map((e) => CrashReportSummary.fromJson(e as Map<String, dynamic>))
          .toList();
    } catch (e) {
      throw ApiException.from(e);
    }
  }
}

final reportsRepositoryProvider = Provider<ReportsRepository>(
  (ref) => ReportsRepository(ref.watch(dioProvider)),
);

/// Selected status filter (null = all).
class ReportFilter extends Notifier<ReportStatus?> {
  @override
  ReportStatus? build() => null;

  void set(ReportStatus? status) => state = status;
}

final reportFilterProvider = NotifierProvider<ReportFilter, ReportStatus?>(ReportFilter.new);

/// The list, reloaded automatically when the filter changes.
final reportsProvider = FutureProvider.autoDispose<List<CrashReportSummary>>((ref) {
  final status = ref.watch(reportFilterProvider);
  return ref.watch(reportsRepositoryProvider).list(status: status);
});
