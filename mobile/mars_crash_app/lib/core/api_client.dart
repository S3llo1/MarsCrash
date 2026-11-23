import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../features/auth/auth_controller.dart';
import 'config.dart';
import 'token_storage.dart';

/// Equivalent of HttpClient + JWT interceptor.
/// Adds the bearer token, and on a 401 refreshes once and retries the request.
final dioProvider = Provider<Dio>((ref) {
  final storage = ref.watch(tokenStorageProvider);

  BaseOptions options() => BaseOptions(
        baseUrl: AppConfig.apiBaseUrl,
        connectTimeout: const Duration(seconds: 15),
        receiveTimeout: const Duration(seconds: 30),
        headers: {'Accept': 'application/json'},
      );

  final dio = Dio(options());
  final refreshDio = Dio(options());
  Future<String?>? refreshing;

  Future<String?> refreshAccessToken() async {
    final refreshToken = await storage.readRefresh();
    if (refreshToken == null) return null;
    try {
      final res = await refreshDio.post('/api/auth/refresh', data: {'refreshToken': refreshToken});
      final data = res.data as Map<String, dynamic>;
      final access = data['accessToken'] as String;
      await storage.save(access: access, refresh: data['refreshToken'] as String);
      return access;
    } catch (_) {
      await storage.clear();
      return null;
    }
  }

  dio.interceptors.add(InterceptorsWrapper(
    onRequest: (options, handler) async {
      final token = await storage.readAccess();
      if (token != null && token.isNotEmpty) {
        options.headers['Authorization'] = 'Bearer $token';
      }
      handler.next(options);
    },
    onError: (error, handler) async {
      final req = error.requestOptions;
      final isAuthCall = req.path.startsWith('/api/auth/');
      if (error.response?.statusCode != 401 || isAuthCall || req.extra['retried'] == true) {
        handler.next(error);
        return;
      }

      refreshing ??= refreshAccessToken().whenComplete(() => refreshing = null);
      final newToken = await refreshing;

      if (newToken == null) {
        ref.read(authProvider.notifier).sessionExpired();
        handler.next(error);
        return;
      }

      try {
        req.headers['Authorization'] = 'Bearer $newToken';
        req.extra['retried'] = true;
        handler.resolve(await dio.fetch(req));
      } on DioException catch (e) {
        handler.next(e);
      }
    },
  ));

  return dio;
});
