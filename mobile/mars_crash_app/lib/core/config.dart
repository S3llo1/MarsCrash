import 'package:flutter/foundation.dart';

class AppConfig {
  static const int apiPort = 5000;

  static String get apiBaseUrl {
    if (kIsWeb) return 'http://localhost:$apiPort';
    if (defaultTargetPlatform == TargetPlatform.android) return 'http://10.0.2.2:$apiPort';
    return 'http://localhost:$apiPort';
  }
}