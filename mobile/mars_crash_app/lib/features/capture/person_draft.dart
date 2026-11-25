/// One person on the report (driver, passenger, pedestrian or bicyclist), in the API's
/// PersonItemDto shape. Used by Sections C and E.
enum PersonKind {
  driver('Driver'),
  passenger('Passenger'),
  pedestrian('Pedestrian'),
  bicyclist('Bicyclist');

  const PersonKind(this.apiName);
  final String apiName;

  bool get isPedestrianSide => this == pedestrian || this == bicyclist;

  /// Role arrives as a name ("Driver") or the enum number (0..3).
  static PersonKind parse(Object? v) {
    final s = v?.toString() ?? '';
    final n = int.tryParse(s);
    if (n != null && n >= 0 && n < values.length) return values[n];
    return values.firstWhere((k) => k.apiName.toLowerCase() == s.toLowerCase(), orElse: () => driver);
  }
}

class PersonDraft {
  PersonDraft({
    required this.kind,
    required this.partyCode,
    this.vehicleLetter = 'A',
    Map<String, String>? values,
    Map<String, String>? licence,
    Map<String, String>? pedestrian,
    this.anyPassengersOrPedestrians,
    Map<String, dynamic>? original,
  })  : v = values ?? {'idType': 'SA ID', 'injurySeverityCode': kind.isPedestrianSide ? '3' : '4', if (!kind.isPedestrianSide) 'seatbeltHelmetCode': '1'},
        lic = licence ?? (kind == PersonKind.driver ? {'licenceType': 'Dl', 'licenceCode': 'B'} : {}),
        ped = pedestrian ?? (kind.isPedestrianSide ? {'positionCode': '1', 'locationCode': '1'} : {}),
        original = original ?? const {};

  PersonKind kind;
  String partyCode;
  String vehicleLetter;
  final Map<String, String> v; // person fields
  final Map<String, String> lic; // driver licence block (licenceType: Dl | Ll | None)
  final Map<String, String> ped; // pedestrian block
  bool? anyPassengersOrPedestrians;
  final Map<String, dynamic> original;

  static const personFields = [
    'seatingPositionCode', 'idType', 'idNumber', 'age', 'countryOfOrigin', 'nationality', 'surname', 'initials',
    'fullNames', 'residentialAddress', 'cellPhone', 'otherPhone', 'otherPhoneType', 'workAddress',
    'populationGroupCode', 'genderCode', 'injurySeverityCode', 'ambulanceAndHospital', 'seatbeltHelmetCode',
    'childRestraintCode', 'alcoholSuspectedCode', 'alcoholTestCode', 'drugSuspectedCode', 'drugTestCode',
  ];
  static const licenceFields = [
    'licenceType', 'licenceNumber', 'issueDate', 'licenceCode', 'licenceCodeOther', 'prPdCode', 'prPdExpiryDate',
  ];
  static const pedestrianFields = [
    'positionCode', 'locationCode', 'manoeuvreCode', 'actionCode', 'actionOther', 'clothingColourCode',
    'clothingOther', 'pedestrianManoeuvreCode',
  ];

  String operator [](String key) => v[key] ?? '';

  String get displayName {
    final name = [v['surname'], v['initials'] ?? v['fullNames']].where((x) => (x ?? '').trim().isNotEmpty).join(', ');
    return name.isEmpty ? 'No name yet' : name;
  }

  factory PersonDraft.fromJson(Map<String, dynamic> j, Map<String, String> vehicleLetterById) {
    String str(Object? x) => x == null ? '' : x.toString();
    final kind = PersonKind.parse(j['role']);
    final licJson = j['driverLicence'] is Map ? Map<String, dynamic>.from(j['driverLicence'] as Map) : null;
    final pedJson = j['pedestrianDetails'] is Map ? Map<String, dynamic>.from(j['pedestrianDetails'] as Map) : null;

    final lic = <String, String>{};
    if (kind == PersonKind.driver) {
      if (licJson == null) {
        lic['licenceType'] = 'None';
      } else {
        for (final k in licenceFields) {
          lic[k] = str(licJson[k]).split('T').first; // dates may arrive as date-time
        }
        final t = str(licJson['licenceType']);
        lic['licenceType'] = switch (t.toLowerCase()) { '0' || 'dl' => 'Dl', '1' || 'll' => 'Ll', _ => t.isEmpty ? 'Dl' : t };
      }
    }

    return PersonDraft(
      kind: kind,
      partyCode: str(j['partyCode']).isEmpty ? (kind.isPedestrianSide ? 'P' : 'A') : str(j['partyCode']),
      vehicleLetter: str(j['vehicleLetter']).isNotEmpty
          ? str(j['vehicleLetter'])
          : vehicleLetterById[str(j['crashVehicleId'])] ?? 'A',
      values: {for (final k in personFields) k: str(j[k])},
      licence: lic,
      pedestrian: {for (final k in pedestrianFields) k: str(pedJson?[k])},
      anyPassengersOrPedestrians: j['anyPassengersOrPedestrians'] as bool?,
      original: j,
    );
  }

  Map<String, dynamic> toRequest() {
    String? clean(String? x) => (x ?? '').trim().isEmpty ? null : x!.trim();
    final isDriver = kind == PersonKind.driver;
    return {
      'role': kind.apiName,
      'partyCode': partyCode,
      'vehicleLetter': kind.isPedestrianSide ? null : vehicleLetter,
      for (final k in personFields)
        if (k != 'age') k: clean(v[k]),
      'idType': clean(v['idType']) ?? 'SA ID',
      'age': int.tryParse(v['age'] ?? ''),
      'nationality': isDriver ? clean(v['nationality']) : null,
      'workAddress': isDriver ? clean(v['workAddress']) : null,
      'anyPassengersOrPedestrians': isDriver ? anyPassengersOrPedestrians : null,
      // No licence ("None") sends no licence block, as agreed for the API.
      'driverLicence': isDriver && lic['licenceType'] != 'None'
          ? {for (final k in licenceFields) k: clean(lic[k])}
          : null,
      'pedestrianDetails': kind.isPedestrianSide ? {for (final k in pedestrianFields) k: clean(ped[k])} : null,
    };
  }
}
