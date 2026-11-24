import 'package:flutter/material.dart';
import '../../core/config.dart';
import '../../core/theme.dart';

class HomeScreen extends StatelessWidget {
  const HomeScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('MARS Crash')),
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.check_circle, color: CrColors.accent, size: 56),
              const SizedBox(height: 12),
              Text('Setup complete', style: Theme.of(context).textTheme.titleLarge),
              const SizedBox(height: 4),
              Text('API: ${AppConfig.apiBaseUrl}'),
            ],
          ),
        ),
      ),
    );
  }
}