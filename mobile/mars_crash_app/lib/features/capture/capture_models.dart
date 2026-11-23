/// GET /api/crash-reports/{id}, the parts the mobile capture needs.
class ReportDetail {
  const ReportDetail({
    required this.id,
    required this.marsId,
    required this.status,
    required this.savedSections,
    required this.vehicles,
  });

  final String id;
  final String marsId;
  final String status;
  final Set<String> savedSections; // e.g. {'A', 'B'}
  final List<Map<String, dynamic>> vehicles; // raw, so fields captured on the web are kept

  bool get isEditable => status == 'New' || status == 'Incomplete';

  factory ReportDetail.fromJson(Map<String, dynamic> j) => ReportDetail(
        id: j['id'].toString(),
        marsId: j['marsId'] as String? ?? '',
        status: j['status'] as String? ?? '',
        savedSections: {
          for (final s in (j['sectionProgress'] as List? ?? const []))
            if ((s as Map)['isSaved'] == true) s['section'].toString(),
        },
        vehicles: [for (final v in (j['vehicles'] as List? ?? const [])) Map<String, dynamic>.from(v as Map)],
      );
}

/// One vehicle being edited in Section B.
class VehicleDraft {
  VehicleDraft({
    required this.letter,
    this.licenceAndDisc = '',
    this.colourAndMake = '',
    this.model = '',
    this.vin = '',
    Set<String>? damageZones,
    Map<String, dynamic>? original,
  })  : damageZones = damageZones ?? <String>{},
        original = original ?? const {};

  final String letter;
  String licenceAndDisc;
  String colourAndMake;
  String model;
  String vin;
  final Set<String> damageZones;

  /// The vehicle as the API returned it. Sent back with our edits on top,
  /// so fields only captured on the web (type, manoeuvre, dangerous goods…) are not wiped.
  final Map<String, dynamic> original;

  factory VehicleDraft.fromJson(Map<String, dynamic> j) => VehicleDraft(
        letter: (j['vehicleLetter'] as String? ?? 'A').toUpperCase(),
        licenceAndDisc: j['licenceAndDiscNumber'] as String? ?? '',
        colourAndMake: j['colourAndMake'] as String? ?? '',
        model: j['model'] as String? ?? '',
        vin: j['vinNumber'] as String? ?? '',
        damageZones: {
          for (final d in (j['damageZones'] as List? ?? const [])) (d as Map)['damageZoneCode'].toString(),
        },
        original: j,
      );

  Map<String, dynamic> toRequest() {
    String? v(String s) => s.trim().isEmpty ? null : s.trim().toUpperCase();
    return {
      ...original,
      'vehicleLetter': letter,
      'licenceAndDiscNumber': v(licenceAndDisc),
      'colourAndMake': v(colourAndMake),
      'model': v(model),
      'vinNumber': v(vin),
      'damageZoneCodes': damageZones.toList()..sort((a, b) => (int.tryParse(a) ?? 0).compareTo(int.tryParse(b) ?? 0)),
    };
  }
}
