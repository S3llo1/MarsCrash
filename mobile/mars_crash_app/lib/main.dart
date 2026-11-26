import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'core/local_store.dart';
import 'core/router.dart';
import 'core/theme.dart';
import 'features/sync/sync_controller.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  final store = await LocalStore.open();
  runApp(ProviderScope(
    overrides: [localStoreProvider.overrideWithValue(store)],
    child: const MarsCrashApp(),
  ));
}

class MarsCrashApp extends ConsumerWidget {
  const MarsCrashApp({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    ref.watch(syncProvider); // starts the background sync engine
    return MaterialApp.router(
      title: 'MARS Crash',
      debugShowCheckedModeBanner: false,
      theme: AppTheme.light,
      routerConfig: ref.watch(routerProvider),
    );
  }
}
