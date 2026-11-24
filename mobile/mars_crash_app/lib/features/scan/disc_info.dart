/// Data read from the PDF417 barcode on a South African vehicle licence disc.
/// Layout (fields split by %): 1 MVL1CC.., 5 disc no, 6 licence no, 7 register no,
/// 8 description, 9 make, 10 model, 11 colour, 12 VIN, 13 engine no, 14 expiry.
class DiscInfo {
  const DiscInfo({
    required this.licenceNumber,
    required this.registerNumber,
    required this.discNumber,
    required this.description,
    required this.make,
    required this.model,
    required this.colour,
    required this.vin,
    required this.engineNumber,
    required this.expiry,
  });

  final String licenceNumber;
  final String registerNumber;
  final String discNumber;
  final String description;
  final String make;
  final String model;
  final String colour;
  final String vin;
  final String engineNumber;
  final String expiry;

  String get colourAndMake => [colour, make].where((s) => s.isNotEmpty).join(' ');

  static DiscInfo? tryParse(String raw) {
    final p = raw.split('%');
    if (p.length < 15 || !p[1].startsWith('MVL')) return null;
    String english(String s) => s.split('/').first.trim(); // "White / Wit" -> "White"
    return DiscInfo(
      discNumber: p[5].trim(),
      licenceNumber: p[6].trim(),
      registerNumber: p[7].trim(),
      description: english(p[8]),
      make: p[9].trim(),
      model: p[10].trim(),
      colour: english(p[11]),
      vin: p[12].trim(),
      engineNumber: p[13].trim(),
      expiry: p[14].trim(),
    );
  }
}
