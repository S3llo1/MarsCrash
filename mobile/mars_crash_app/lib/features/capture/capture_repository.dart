import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import 'capture_models.dart';

/// Report detail + section saves.
class CaptureRepository {
  CaptureRepository(this._dio);
  final Dio _dio;

  Future<ReportDetail> get(String id) async {
    try {
      final res = await _dio.get('/api/crash-reports/$id');
      return ReportDetail.fromJson(res.data as Map<String, dynamic>);
    } catch (e) {
      throw ApiException.from(e);
    }
  }

  Future<void> saveVehicles(String id, List<VehicleDraft> vehicles) async {
    try {
      await _dio.put('/api/crash-reports/$id/section-b', data: {
        'vehicles': [for (final v in vehicles) v.toRequest()],
      });
    } catch (e) {
      throw ApiException.from(e);
    }
  }
}

final captureRepositoryProvider = Provider<CaptureRepository>((ref) => CaptureRepository(ref.watch(dioProvider)));

final reportDetailProvider = FutureProvider.autoDispose.family<ReportDetail, String>(
  (ref, id) => ref.watch(captureRepositoryProvider).get(id),
);
