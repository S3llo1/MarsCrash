import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import '../../core/token_storage.dart';
import 'auth_models.dart';

/// All /api/auth HTTP calls live here (never in widgets).
class AuthRepository {
  AuthRepository(this._dio, this._storage);

  final Dio _dio;
  final TokenStorage _storage;

  Future<AuthUser> login(String identifier, String password) =>
      _issue('/api/auth/login', {'identifier': identifier, 'password': password});

  Future<AuthUser> verifyOtp(String identifier, String otpCode, {String? newPassword}) =>
      _issue('/api/auth/verify-otp', {
        'identifier': identifier,
        'otpCode': otpCode,
        'newPassword': newPassword,
      });

  /// Called on app start: swaps the stored refresh token for a fresh session.
  Future<AuthUser?> restore() async {
    final refresh = await _storage.readRefresh();
    if (refresh == null) return null;
    try {
      return await _issue('/api/auth/refresh', {'refreshToken': refresh});
    } on ApiException catch (e) {
      if (e.statusCode == 401) await _storage.clear();
      return null;
    }
  }

  Future<void> logout() => _storage.clear();

  /// GET /api/auth/me: scope and jurisdiction of the signed-in user.
  Future<Map<String, dynamic>> me() async {
    try {
      final res = await _dio.get('/api/auth/me');
      return res.data as Map<String, dynamic>;
    } catch (e) {
      throw ApiException.from(e);
    }
  }

  Future<AuthUser> _issue(String path, Map<String, dynamic> body) async {
    try {
      final res = await _dio.post(path, data: body);
      final session = AuthSession.fromJson(res.data as Map<String, dynamic>);
      await _storage.save(access: session.accessToken, refresh: session.refreshToken);
      return session.user;
    } catch (e) {
      throw ApiException.from(e);
    }
  }
}

final authRepositoryProvider = Provider<AuthRepository>(
  (ref) => AuthRepository(ref.watch(dioProvider), ref.watch(tokenStorageProvider)),
);
