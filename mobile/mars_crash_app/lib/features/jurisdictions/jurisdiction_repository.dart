import 'dart:math' as math;
import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import '../../core/local_store.dart';

class Office {
  const Office({
    required this.id,
    required this.name,
    required this.stationCode,
    required this.officeType,
    this.districtId,
    this.provinceId,
    this.distanceKm,
    this.lat,
    this.lng,
    this.districtName,
  });

  final String id;
  final String name;
  final String? stationCode;
  final String? officeType;
  final String? districtId;
  final int? provinceId;
  final double? distanceKm;
  final double? lat;
  final double? lng;
  final String? districtName;

  bool get isSaps => officeType?.toLowerCase() == 'saps';

  /// "SAPS station" / "Metro police / traffic", never the raw API value.
  String get typeLabel => isSaps ? 'SAPS station' : 'Metro police / traffic';

  Office withDistance(double km) => Office(
      id: id, name: name, stationCode: stationCode, officeType: officeType, districtId: districtId,
      provinceId: provinceId, distanceKm: km, lat: lat, lng: lng, districtName: districtName);

  /// Accepts the office shapes the API uses (lists, nearest, match and the compact offline directory).
  factory Office.fromJson(Map<String, dynamic> j) => Office(
        id: j['id'].toString(),
        name: j['name'] as String? ?? '',
        stationCode: (j['stationCode'] ?? j['code']) as String?,
        officeType: (j['officeType'] ?? j['type']) as String?,
        districtId: j['districtId']?.toString(),
        provinceId: (j['provinceId'] as num?)?.toInt(),
        distanceKm: (j['distanceKm'] as num?)?.toDouble(),
        lat: ((j['lat'] ?? j['latitude']) as num?)?.toDouble(),
        lng: ((j['lng'] ?? j['longitude']) as num?)?.toDouble(),
        districtName: j['districtName'] as String?,
      );
}

/// CR1 Rule 6 suggestion for a crash point: the responsible SAPS station and the metro / traffic office.
class JurisdictionMatch {
  const JurisdictionMatch({required this.station, required this.method, required this.metro, required this.nearby, this.offline = false});
  final Office? station;
  final String method; // Precinct | Nearest | TooFar | OutsideSouthAfrica | None
  final Office? metro;
  final List<Office> nearby;
  final bool offline; // worked out on the phone from the cached station list

  String get reason => switch (method) {
        'Precinct' => 'Crash point is inside this precinct',
        'Nearest' => 'Nearest SAPS station${station?.distanceKm == null ? '' : ' · ${station!.distanceKm!.toStringAsFixed(1)} km'} — confirm it covers this area${offline ? ' (offline)' : ''}',
        'TooFar' => 'No station on record within ${maxSuggestKm.toStringAsFixed(0)} km — choose the district and station',
        'OutsideSouthAfrica' => 'Your location is outside South Africa — choose manually',
        _ => 'No station found nearby — choose manually',
      };

  /// Only a precinct or a close nearest station is trusted enough to pre-select the district.
  bool get isConfident => station != null && (method == 'Precinct' || method == 'Nearest');
}

class Province {
  const Province(this.id, this.code, this.name);
  final int id;
  final String code;
  final String name;
}

class District {
  const District(this.id, this.name);
  final String id;
  final String name;
}

/// /api/jurisdictions and /api/lookups calls.
/// Jurisdiction lookups. Province/district/station lists are cached so a report
/// can still be started offline (choose manually) once they've been loaded online.
class JurisdictionRepository {
  JurisdictionRepository(this._dio, this._store);
  final Dio _dio;
  final LocalStore _store;

  /// The station responsible for a crash point (CR1 Rule 6): the server's precinct match when online,
  /// otherwise the nearest SAPS station from the cached national list.
  Future<JurisdictionMatch> match(double lat, double lng) async {
    try {
      final res = await _dio.get('/api/jurisdictions/at', queryParameters: {'lat': lat, 'lng': lng});
      final j = Map<String, dynamic>.from(res.data as Map);
      Office? office(Object? o) => o == null ? null : Office.fromJson(Map<String, dynamic>.from(o as Map));
      return JurisdictionMatch(
        station: office(j['station']),
        method: j['method'] as String? ?? 'None',
        metro: office(j['metro']),
        nearby: [for (final o in (j['nearby'] as List? ?? const [])) office(o)!],
      );
    } catch (e) {
      final err = ApiException.from(e);
      if (err.statusCode != null) throw err;
      return matchOffline(lat, lng, await directory());
    }
  }

  /// Nearest-station match on the phone, from the cached list (no signal at the scene).
  static JurisdictionMatch matchOffline(double lat, double lng, List<Office> offices) {
    if (!inSouthAfrica(lat, lng)) {
      return const JurisdictionMatch(station: null, method: 'OutsideSouthAfrica', metro: null, nearby: [], offline: true);
    }
    final ranked = [
      for (final o in offices)
        if (o.lat != null && o.lng != null) o.withDistance(haversineKm(lat, lng, o.lat!, o.lng!)),
    ]..sort((a, b) => a.distanceKm!.compareTo(b.distanceKm!));
    final station = ranked.where((o) => o.isSaps).firstOrNull;
    final metro = station == null ? null : ranked.where((o) => !o.isSaps && o.districtId == station.districtId).firstOrNull;
    return JurisdictionMatch(
      station: station,
      method: station == null ? 'None' : (station.distanceKm! <= maxSuggestKm ? 'Nearest' : 'TooFar'),
      metro: metro,
      nearby: ranked.take(5).toList(),
      offline: true,
    );
  }

  /// Every active office, kept on the phone for offline matching and the map. Re-downloaded only when it changed.
  Future<List<Office>> directory() async {
    final cached = _store.get<Map<dynamic, dynamic>>('lookup.officeDirectory');
    List<Office> parse(Map<dynamic, dynamic> m) =>
        [for (final o in (m['offices'] as List? ?? const [])) Office.fromJson(Map<String, dynamic>.from(o as Map))];
    try {
      final res = await _dio.get(
        '/api/jurisdictions/offices',
        queryParameters: {if (cached?['version'] != null) 'version': cached!['version']},
        options: Options(validateStatus: (s) => s == 200 || s == 304),
      );
      if (res.statusCode == 304 && cached != null) return parse(cached);
      final fresh = Map<String, dynamic>.from(res.data as Map);
      await _store.put('lookup.officeDirectory', fresh);
      return parse(fresh);
    } catch (e) {
      if (cached != null) return parse(cached);
      throw ApiException.from(e);
    }
  }

  Future<List<Office>> nearestOffices(double lat, double lng) async {
    try {
      final res = await _dio.get('/api/jurisdictions/nearest-offices', queryParameters: {'lat': lat, 'lng': lng});
      return (res.data as List).map((e) => Office.fromJson(e as Map<String, dynamic>)).toList();
    } catch (e) {
      throw ApiException.from(e);
    }
  }

  Future<List<Province>> provinces() async {
    final raw = await _cached('lookup.provinces', () async {
      final res = await _dio.get('/api/lookups');
      return (res.data as Map<String, dynamic>)['provinces'] as List;
    });
    return raw
        .map((p) => Province((p['id'] as num).toInt(), p['code'] as String? ?? '', p['name'] as String? ?? ''))
        .toList();
  }

  Future<List<District>> districts(int provinceId) async {
    final raw = await _cached('lookup.districts.$provinceId', () async {
      final res = await _dio.get('/api/jurisdictions/provinces/$provinceId/districts');
      return res.data as List;
    });
    return raw.map((d) => District(d['id'].toString(), d['name'] as String? ?? '')).toList();
  }

  Future<List<Office>> offices(String districtId) async {
    final raw = await _cached('lookup.offices.$districtId', () async {
      final res = await _dio.get('/api/jurisdictions/districts/$districtId/offices');
      return res.data as List;
    });
    return raw.map((e) => Office.fromJson(Map<String, dynamic>.from(e as Map))).toList();
  }

  Future<List<dynamic>> _cached(String key, Future<List<dynamic>> Function() fetch) async {
    try {
      final fresh = await fetch();
      await _store.put(key, fresh);
      return fresh;
    } catch (e) {
      final err = ApiException.from(e);
      final cached = _store.get<List<dynamic>>(key);
      if (err.statusCode == null && cached != null) return cached;
      throw err;
    }
  }
}

final jurisdictionRepositoryProvider = Provider<JurisdictionRepository>(
  (ref) => JurisdictionRepository(ref.watch(dioProvider), ref.watch(localStoreProvider)),
);

/// Distance in km between two WGS84 points.
/// Same limits as the API (LookupService): beyond 60 km the nearest station is not a sensible guess.
const double maxSuggestKm = 60;
bool inSouthAfrica(double lat, double lng) => lat >= -35.2 && lat <= -22.0 && lng >= 16.3 && lng <= 33.0;

/// The offices of one district, SAPS first, each nearest first (distance from the crash point when known).
List<Office> officesInDistrict(List<Office> all, String districtId, {double? lat, double? lng}) {
  final list = [
    for (final o in all)
      if (o.districtId == districtId)
        (lat != null && lng != null && o.lat != null && o.lng != null) ? o.withDistance(haversineKm(lat, lng, o.lat!, o.lng!)) : o,
  ];
  int rank(Office o) => o.isSaps ? 0 : 1;
  list.sort((a, b) {
    final t = rank(a).compareTo(rank(b));
    if (t != 0) return t;
    if (a.distanceKm != null && b.distanceKm != null) return a.distanceKm!.compareTo(b.distanceKm!);
    return a.name.compareTo(b.name);
  });
  return list;
}

double haversineKm(double lat1, double lon1, double lat2, double lon2) {
  const r = 6371.0;
  double rad(double d) => d * math.pi / 180;
  final dLat = rad(lat2 - lat1), dLon = rad(lon2 - lon1);
  final a = math.sin(dLat / 2) * math.sin(dLat / 2) + math.cos(rad(lat1)) * math.cos(rad(lat2)) * math.sin(dLon / 2) * math.sin(dLon / 2);
  return 2 * r * math.atan2(math.sqrt(a), math.sqrt(1 - a));
}

/// The national office list (cached on the phone), for offline matching and plotting stations on the map.
final officeDirectoryProvider = FutureProvider<List<Office>>((ref) => ref.watch(jurisdictionRepositoryProvider).directory());
