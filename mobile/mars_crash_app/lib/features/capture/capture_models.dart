import '../attachments/attachment_models.dart';

/// GET /api/crash-reports/{id}, the parts the mobile capture needs.
class ReportDetail {
  const ReportDetail({
    required this.id,
    required this.marsId,
    required this.status,
    required this.savedSections,
    required this.vehicles,
    required this.attachments,
    required this.raw,
  });

  final String id;
  final String marsId;
  final String status;
  final Set<String> savedSections; // e.g. {'A', 'B'}
  final List<Map<String, dynamic>> vehicles; // raw, so fields captured on the web are kept
  final List<Attachment> attachments;
  final Map<String, dynamic> raw; // full detail JSON, for hydrating section forms

  bool get isEditable => status == 'New' || status == 'Incomplete';
  String get displayId => marsId.isEmpty ? 'Pending MARS ID' : marsId;

  factory ReportDetail.fromJson(Map<String, dynamic> j) => ReportDetail(
        id: j['id'].toString(),
        marsId: j['marsId'] as String? ?? '',
        status: j['status'] as String? ?? '',
        savedSections: {
          for (final s in (j['sectionProgress'] as List? ?? const []))
            if ((s as Map)['isSaved'] == true) s['section'].toString(),
        },
        vehicles: [for (final v in (j['vehicles'] as List? ?? const [])) Map<String, dynamic>.from(v as Map)],
        attachments: [
          for (final a in (j['attachments'] as List? ?? const [])) Attachment.fromJson(Map<String, dynamic>.from(a as Map)),
        ],
        raw: j,
      );

  Map<String, dynamic> map(String key) =>
      raw[key] is Map ? Map<String, dynamic>.from(raw[key] as Map) : <String, dynamic>{};

  List<Map<String, dynamic>> list(String key) =>
      [for (final e in (raw[key] as List? ?? const [])) Map<String, dynamic>.from(e as Map)];
}

/// One vehicle being edited in Section B. Field names are the API's (VehicleItemDto).
class VehicleDraft {
  VehicleDraft({
    required this.letter,
    Map<String, String>? values,
    Set<String>? damageZones,
    Map<String, String>? dangerousGoods,
    Map<String, dynamic>? original,
  })  : v = values ?? {...newVehicleDefaults},
        damageZones = damageZones ?? <String>{},
        dg = dangerousGoods ?? {},
        original = original ?? const {};

  final String letter;
  final Map<String, String> v;
  final Set<String> damageZones;
  final Map<String, String> dg; // dangerous goods block

  /// The vehicle as the API returned it. Sent back under our edits so nothing captured elsewhere is lost.
  final Map<String, dynamic> original;

  static const fields = [
    'vehicleTypeCode', 'vehicleTypeOther', 'registrationCountryCode', 'licenceAndDiscNumber', 'colourAndMake',
    'model', 'vinNumber', 'trailerLicenceNumbers', 'specialFunctionCode', 'specialFunctionOther',
    'carriedPassengersForRewardCode', 'driverLicenceFitsVehicleCode', 'privateOrBusinessUseCode',
    'breakdownCompanyDetails', 'positionBeforeCrashCode', 'manoeuvreCode', 'manoeuvreOther',
    'roadSegmentGradeCode', 'tyreBurstObservedCode', 'vehicleLightsConditionCode', 'specialObservationComment',
  ];
  static const dgFields = [
    'dangerousGoodsCarriedCode', 'spillageObservedCode', 'vapourObservedCode', 'placardDisplayedCode',
    'unNumber', 'companyName', 'emergencyServicesActivated',
  ];

  /// Same defaults the web uses for a new vehicle.
  static const newVehicleDefaults = {
    'vehicleTypeCode': '01',
    'registrationCountryCode': '1',
    'specialFunctionCode': '1',
    'positionBeforeCrashCode': '1',
    'manoeuvreCode': '9',
  };

  String operator [](String key) => v[key] ?? '';

  factory VehicleDraft.fromJson(Map<String, dynamic> j) {
    String str(Object? x) => x == null ? '' : x.toString();
    final dgJson = j['dangerousGoods'] is Map ? Map<String, dynamic>.from(j['dangerousGoods'] as Map) : const <String, dynamic>{};
    return VehicleDraft(
      letter: str(j['vehicleLetter']).isEmpty ? 'A' : str(j['vehicleLetter']).toUpperCase(),
      values: {for (final k in fields) k: str(j[k])},
      dangerousGoods: {for (final k in dgFields) k: str(dgJson[k])},
      // Queued (not yet synced) saves carry plain codes; server copies carry objects.
      damageZones: j['damageZoneCodes'] is List
          ? {for (final c in j['damageZoneCodes'] as List) c.toString()}
          : {for (final d in (j['damageZones'] as List? ?? const [])) (d as Map)['damageZoneCode'].toString()},
      original: j,
    );
  }

  Map<String, dynamic> toRequest() {
    String? clean(String? x) => (x ?? '').trim().isEmpty ? null : x!.trim();
    final carried = dg['dangerousGoodsCarriedCode'];
    return {
      ...original,
      for (final k in fields) k: clean(v[k]),
      'vehicleLetter': letter,
      'damageZoneCodes': damageZones.toList()..sort((a, b) => (int.tryParse(a) ?? 0).compareTo(int.tryParse(b) ?? 0)),
      'dangerousGoods': carried == null || carried.isEmpty
          ? original['dangerousGoods']
          : {for (final k in dgFields) k: carried == '1' || k == 'dangerousGoodsCarriedCode' ? clean(dg[k]) : null},
    };
  }
}
