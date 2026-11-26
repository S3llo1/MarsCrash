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

  /// Step 1: checks the password; the server sends a one-time PIN. No tokens yet.
  Future<LoginChallenge> login(String identifier, String password) =>
      _challenge('/api/auth/login', {'identifier': identifier, 'password': password});

  /// Step 2: the PIN for the challenge starts the session.
  Future<AuthUser> verifyLogin(String challengeId, String otpCode) =>
      _issue('/api/auth/login/verify', {'challengeId': challengeId, 'otpCode': otpCode});

  /// A new PIN for an open challenge (optionally by the other channel); the old PIN stops working.
  Future<LoginChallenge> resendLogin(String challengeId, {String? channel}) =>
      _challenge('/api/auth/login/resend', {'challengeId': challengeId, 'channel': channel});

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

  /// Ends the session on the server too (the refresh token stops working), then forgets it here.
  Future<void> logout() async {
    final refresh = await _storage.readRefresh();
    if (refresh != null) {
      try {
        await _dio.post('/api/auth/logout', data: {'refreshToken': refresh});
      } catch (_) {
        // Offline or already expired: signing out on the phone must never fail.
      }
    }
    await _storage.clear();
  }

  /// GET /api/auth/me: scope and jurisdiction of the signed-in user.
  Future<Map<String, dynamic>> me() async {
    try {
      final res = await _dio.get('/api/auth/me');
      return res.data as Map<String, dynamic>;
    } catch (e) {
      throw ApiException.from(e);
    }
  }

  Future<LoginChallenge> _challenge(String path, Map<String, dynamic> body) async {
    try {
      final res = await _dio.post(path, data: body);
      return LoginChallenge.fromJson(res.data as Map<String, dynamic>);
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
