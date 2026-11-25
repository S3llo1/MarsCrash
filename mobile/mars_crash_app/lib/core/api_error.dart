import 'package:dio/dio.dart';

/// One error type for the whole app. Repositories convert every failure into this.
class ApiException implements Exception {
  ApiException(this.message, {this.statusCode, this.code, this.fieldErrors = const {}});

  final String message;
  final int? statusCode;
  final String? code; // e.g. AccountPendingActivation, PasswordRequired

  /// 400 ValidationProblem errors by field, e.g. {'MissingSections': ['Section A (Location)']}.
  final Map<String, List<String>> fieldErrors;

  @override
  String toString() => message;

  factory ApiException.from(Object e) {
    if (e is ApiException) return e;
    if (e is! DioException) return ApiException('Unexpected error: $e');

    final res = e.response;
    if (res == null) {
      final timedOut = e.type == DioExceptionType.connectionTimeout ||
          e.type == DioExceptionType.receiveTimeout ||
          e.type == DioExceptionType.sendTimeout;
      return ApiException(timedOut
          ? 'The server took too long to respond.'
          : 'Cannot reach the server. Check that the API is running.');
    }

    String? message;
    String? code;
    var fields = <String, List<String>>{};
    final data = res.data;
    if (data is Map) {
      code = data['code']?.toString();
      // Field errors (ValidationProblem) first, then legacy { error }, then ProblemDetails.
      if (data['errors'] is Map && (data['errors'] as Map).isNotEmpty) {
        fields = {
          for (final e in (data['errors'] as Map).entries)
            e.key.toString(): [for (final v in (e.value is List ? e.value as List : [e.value])) v.toString()],
        };
        message = (data['errors'] as Map)
            .values
            .expand((v) => v is List ? v : [v])
            .map((v) => v.toString())
            .join('\n');
      } else if (data['error'] != null) {
        message = data['error'].toString();
      } else if (data['detail'] != null) {
        message = data['detail'].toString();
      } else if (data['title'] != null) {
        message = data['title'].toString();
      }
    }

    message ??= switch (res.statusCode) {
      401 => 'Your session has expired. Please sign in again.',
      403 => 'You do not have access to this.',
      404 => 'Not found.',
      _ => 'Something went wrong (${res.statusCode}).',
    };
    return ApiException(message, statusCode: res.statusCode, code: code, fieldErrors: fields);
  }
}
