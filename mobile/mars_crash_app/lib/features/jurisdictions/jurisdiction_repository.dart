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
  });

  final String id;
  final String name;
  final String? stationCode;
  final String? officeType;
  final String? districtId;
  final int? provinceId;
  final double? distanceKm;

  factory Office.fromJson(Map<String, dynamic> j) => Office(
        id: j['id'].toString(),
        name: j['name'] as String? ?? '',
        stationCode: j['stationCode'] as String?,
        officeType: j['officeType'] as String?,
        districtId: j['districtId']?.toString(),
        provinceId: (j['provinceId'] as num?)?.toInt(),
        distanceKm: (j['distanceKm'] as num?)?.toDouble(),
      );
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
