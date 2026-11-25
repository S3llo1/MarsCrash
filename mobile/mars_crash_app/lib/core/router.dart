import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../features/attachments/attachments_screen.dart';
import '../features/auth/auth_controller.dart';
import '../features/auth/login_screen.dart';
import '../features/auth/splash_screen.dart';
import '../features/auth/verify_otp_screen.dart';
import '../features/capture/capture_screen.dart';
import '../features/crash_reports/new_report_screen.dart';
import '../features/crash_reports/reports_screen.dart';
import '../features/crash_reports/search_screen.dart';
import '../features/scan/disc_info.dart';
import '../features/scan/scan_screen.dart';
import '../features/sync/sync_screen.dart';

final routerProvider = Provider<GoRouter>((ref) {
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
        builder: (context, state) => VerifyOtpScreen(identifier: state.uri.queryParameters['id'] ?? ''),
      ),
      GoRoute(path: '/reports', builder: (context, state) => const ReportsScreen()),
      GoRoute(
        path: '/reports/new',
        builder: (context, state) => NewReportScreen(initialDisc: state.extra as DiscInfo?),
      ),
      GoRoute(
        path: '/reports/:id/capture',
        builder: (context, state) => CaptureScreen(
          reportId: state.pathParameters['id']!,
          initialDisc: state.extra as DiscInfo?,
          readOnly: state.uri.queryParameters['view'] == '1',
        ),
      ),
      GoRoute(
        path: '/reports/:id/attachments',
        builder: (context, state) => AttachmentsScreen(reportId: state.pathParameters['id']!),
      ),
      GoRoute(path: '/search', builder: (context, state) => const SearchScreen()),
      GoRoute(path: '/sync', builder: (context, state) => const SyncScreen()),
      GoRoute(
        path: '/scan',
        builder: (context, state) => ScanScreen(
          mode: state.uri.queryParameters['mode'] == 'barcode' ? ScanMode.barcode : ScanMode.disc,
        ),
      ),
    ],
  );
});
