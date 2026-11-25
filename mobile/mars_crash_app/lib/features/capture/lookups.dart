import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/local_store.dart';
import 'form_kit.dart';

/// CR1 code lists served by GET /api/lookups (categories), cached for offline use.
/// Fallbacks cover the lists the form needs if the phone has never been online.
class Lookups {
  const Lookups(this._categories);
  final Map<String, List<CodeOption>> _categories;

  List<CodeOption> get vehicleTypes => _categories['VehicleType'] ?? const [];
  List<CodeOption> get licenceCodes => _categories['LicenceCode'] ?? _licenceFallback;
  List<CodeOption> get injurySeverity => _categories['InjurySeverity'] ?? _severityFallback;

  static const _severityFallback = [
    CodeOption('1', 'Fatal'), CodeOption('2', 'Serious'), CodeOption('3', 'Slight'), CodeOption('4', 'No injury'),
  ];
  static const _licenceFallback = [
    CodeOption('A1', 'A1'), CodeOption('A', 'A'), CodeOption('B', 'B'), CodeOption('EB', 'EB'),
    CodeOption('C1', 'C1'), CodeOption('C', 'C'), CodeOption('EC1', 'EC1'), CodeOption('EC', 'EC'),
  ];

  static Lookups fromJson(Map<String, dynamic>? j) {
    final cats = (j?['categories'] as Map?) ?? const {};
    return Lookups({
      for (final e in cats.entries)
        e.key.toString(): [
          for (final o in (e.value as List))
            CodeOption((o as Map)['code'].toString(), (o['label'] ?? o['code']).toString()),
        ],
    });
  }
}

final lookupsProvider = FutureProvider<Lookups>((ref) async {
  final store = ref.watch(localStoreProvider);
  try {
    final res = await ref.watch(dioProvider).get('/api/lookups');
    final json = Map<String, dynamic>.from(res.data as Map);
    await store.put('lookup.all', json);
    return Lookups.fromJson(json);
  } catch (_) {
    return Lookups.fromJson(store.get<Map<String, dynamic>>('lookup.all'));
  }
});
