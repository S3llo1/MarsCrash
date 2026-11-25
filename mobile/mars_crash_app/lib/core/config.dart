import 'package:flutter/foundation.dart';

class AppConfig {
  static const int apiPort = 5000;

  static String get apiBaseUrl {
    if (kIsWeb) return 'http://localhost:$apiPort';
    if (defaultTargetPlatform == TargetPlatform.android) return 'http://10.0.2.2:$apiPort';
    return 'http://localhost:$apiPort';
  }
}

/// Map used to plot crash locations. Tiles are raster XYZ, so any provider works without code changes:
/// change [tileUrl] (and [attribution]) here, or at build time with
/// `--dart-define=MAP_TILE_URL=… --dart-define=MAP_ATTRIBUTION=…`.
///
/// Default: OpenStreetMap, which needs no key. Its tile policy asks heavy users to run or buy their own tiles
/// (e.g. MapTiler, Stadia, Esri) before production; [userAgent] identifies the app to the tile server.
class MapConfig {
  static const tileUrl = String.fromEnvironment(
    'MAP_TILE_URL',
    defaultValue: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
  );
  static const attribution = String.fromEnvironment('MAP_ATTRIBUTION', defaultValue: '© OpenStreetMap contributors');
  static const userAgent = 'za.gov.marscrash.app';
  static const maxZoom = 19.0;

  /// Zoom for a single crash pin (street level).
  static const pinZoom = 16.0;

  /// When no position is known yet: centre of South Africa.
  static const fallbackLat = -28.8;
  static const fallbackLng = 24.7;
  static const fallbackZoom = 5.0;
}
