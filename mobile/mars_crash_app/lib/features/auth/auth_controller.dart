import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'auth_models.dart';
import 'auth_repository.dart';

enum AuthStatus { unknown, signedOut, signedIn }

class AuthState {
  const AuthState(this.status, [this.user]);
  final AuthStatus status;
  final AuthUser? user;
}

/// Equivalent of an auth signal store.
class AuthController extends Notifier<AuthState> {
  @override
  AuthState build() {
    Future.microtask(_restore);
    return const AuthState(AuthStatus.unknown);
  }

  AuthRepository get _repo => ref.read(authRepositoryProvider);

  Future<void> _restore() async {
    final user = await _repo.restore();
    state = user == null ? const AuthState(AuthStatus.signedOut) : AuthState(AuthStatus.signedIn, user);
  }

  Future<void> login(String identifier, String password) async {
    final user = await _repo.login(identifier, password);
    state = AuthState(AuthStatus.signedIn, user);
  }

  Future<void> verifyOtp(String identifier, String otp, {String? newPassword}) async {
    final user = await _repo.verifyOtp(identifier, otp, newPassword: newPassword);
    state = AuthState(AuthStatus.signedIn, user);
  }

  Future<void> logout() async {
    await _repo.logout();
    state = const AuthState(AuthStatus.signedOut);
  }

  void sessionExpired() => state = const AuthState(AuthStatus.signedOut);
}

final authProvider = NotifierProvider<AuthController, AuthState>(AuthController.new);
