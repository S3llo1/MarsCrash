import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';

/// /api/crash-reports/{id}/attachments calls.
class AttachmentsRepository {
  AttachmentsRepository(this._dio);
  final Dio _dio;

  /// multipart: file in the form; category, vehicleId, personId in the query string
  /// (that is how the minimal API binds them).
  Future<void> upload({
    required String reportId,
    required String filePath,
    required String fileName,
    required String category, // AttachmentCategory name
    String? vehicleId,
    void Function(double progress)? onProgress,
    CancelToken? cancelToken,
  }) async {
    try {
      final form = FormData.fromMap({'file': await MultipartFile.fromFile(filePath, filename: fileName)});
      await _dio.post(
        '/api/crash-reports/$reportId/attachments',
        data: form,
        queryParameters: {'category': category, if (vehicleId != null) 'vehicleId': vehicleId},
        cancelToken: cancelToken,
        options: Options(sendTimeout: const Duration(minutes: 2), receiveTimeout: const Duration(minutes: 1)),
        onSendProgress: (sent, total) {
          if (total > 0) onProgress?.call(sent / total);
        },
      );
    } catch (e) {
      throw ApiException.from(e);
    }
  }

  Future<Uint8List> download(String reportId, String attachmentId) async {
    try {
      final res = await _dio.get<List<int>>(
        '/api/crash-reports/$reportId/attachments/$attachmentId',
        options: Options(responseType: ResponseType.bytes),
      );
      return Uint8List.fromList(res.data ?? const []);
    } catch (e) {
      throw ApiException.from(e);
    }
  }
}

final attachmentsRepositoryProvider =
    Provider<AttachmentsRepository>((ref) => AttachmentsRepository(ref.watch(dioProvider)));

/// Downloaded file bytes per (reportId, attachmentId), released when no longer shown.
final attachmentBytesProvider =
    FutureProvider.autoDispose.family<Uint8List, ({String reportId, String attachmentId})>(
  (ref, key) => ref.watch(attachmentsRepositoryProvider).download(key.reportId, key.attachmentId),
);
