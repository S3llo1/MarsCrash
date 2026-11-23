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

/// All reports in the user's jurisdiction. Filtering/search happen on the device
/// so the header stats always reflect everything.
final reportsProvider = FutureProvider.autoDispose<List<CrashReportSummary>>(
  (ref) => ref.watch(reportsRepositoryProvider).list(),
);

class ReportFilter extends Notifier<ReportGroup> {
  @override
  ReportGroup build() => ReportGroup.all;
  void set(ReportGroup group) => state = group;
}

final reportFilterProvider = NotifierProvider<ReportFilter, ReportGroup>(ReportFilter.new);

class ReportSearch extends Notifier<String> {
  @override
  String build() => '';
  void set(String value) => state = value.trim();
}

final reportSearchProvider = NotifierProvider<ReportSearch, String>(ReportSearch.new);
