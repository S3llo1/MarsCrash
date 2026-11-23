import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../features/auth/auth_controller.dart';
import '../features/auth/login_screen.dart';
import '../features/auth/splash_screen.dart';
import '../features/auth/verify_otp_screen.dart';
import '../features/crash_reports/reports_screen.dart';

final routerProvider = Provider<GoRouter>((ref) {
  // Re-run redirect whenever auth state changes (like an auth guard).
  final refresh = ValueNotifier<int>(0);
  ref.listen<AuthState>(authProvider, (_, _) => refresh.value++);
  ref.onDispose(refresh.dispose);

  return GoRouter(
    initialLocation: '/reports',
    refreshListenable: refresh,
    redirect: (context, state) {
      final auth = ref.read(authProvider);
      final loc = state.matchedLocation;
      final onAuthPage = loc == '/login' || loc == '/verify-otp';

      switch (auth.status) {
        case AuthStatus.unknown:
          return loc == '/splash' ? null : '/splash';
        case AuthStatus.signedOut:
          return onAuthPage ? null : '/login';
        case AuthStatus.signedIn:
          return onAuthPage || loc == '/splash' ? '/reports' : null;
      }
    },
    routes: [
      GoRoute(path: '/splash', builder: (context, state) => const SplashScreen()),
      GoRoute(path: '/login', builder: (context, state) => const LoginScreen()),
      GoRoute(
        path: '/verify-otp',
        builder: (context, state) => VerifyOtpScreen(
          identifier: state.uri.queryParameters['id'] ?? '',
        ),
      ),
      GoRoute(path: '/reports', builder: (context, state) => const ReportsScreen()),
    ],
  );
});
