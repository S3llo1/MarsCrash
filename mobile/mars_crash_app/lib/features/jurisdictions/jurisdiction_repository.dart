import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';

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
class JurisdictionRepository {
  JurisdictionRepository(this._dio);
  final Dio _dio;

  Future<List<Office>> nearestOffices(double lat, double lng) => _run(() async {
        final res = await _dio.get('/api/jurisdictions/nearest-offices', queryParameters: {'lat': lat, 'lng': lng});
        return (res.data as List).map((e) => Office.fromJson(e as Map<String, dynamic>)).toList();
      });

  Future<List<Province>> provinces() => _run(() async {
        final res = await _dio.get('/api/lookups');
        return ((res.data as Map<String, dynamic>)['provinces'] as List)
            .map((p) => Province((p['id'] as num).toInt(), p['code'] as String? ?? '', p['name'] as String? ?? ''))
            .toList();
      });

  Future<List<District>> districts(int provinceId) => _run(() async {
        final res = await _dio.get('/api/jurisdictions/provinces/$provinceId/districts');
        return (res.data as List).map((d) => District(d['id'].toString(), d['name'] as String? ?? '')).toList();
      });

  Future<List<Office>> offices(String districtId) => _run(() async {
        final res = await _dio.get('/api/jurisdictions/districts/$districtId/offices');
        return (res.data as List).map((e) => Office.fromJson(e as Map<String, dynamic>)).toList();
      });

  Future<T> _run<T>(Future<T> Function() call) async {
    try {
      return await call();
    } catch (e) {
      throw ApiException.from(e);
    }
  }
}

final jurisdictionRepositoryProvider =
    Provider<JurisdictionRepository>((ref) => JurisdictionRepository(ref.watch(dioProvider)));
