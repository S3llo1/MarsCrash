import 'package:flutter/material.dart';
import '../../core/theme.dart';

/// Upload categories. The API name must match the backend's AttachmentCategory enum exactly.
/// Check these names against AttachmentCategory.cs and adjust apiName if they differ.
enum EvidenceCategory {
  damagePhoto('DamagePhoto', 'Damage photo', Icons.car_crash_outlined),
  appendix('Appendix', 'Appendix', Icons.description_outlined),
  scannedForm('ScannedCr1', 'Scanned CR1 form', Icons.document_scanner_outlined);

  const EvidenceCategory(this.apiName, this.label, this.icon);
  final String apiName;
  final String label;
  final IconData icon;
}

enum ReviewState {
  pending('Pending review', CrColors.amberInk, CrColors.amberSoft),
  verified('Verified', CrColors.accent, CrColors.accentSoft),
  rejected('Rejected', CrColors.danger, Color(0xFFFBEDEB));

  const ReviewState(this.label, this.color, this.background);
  final String label;
  final Color color;
  final Color background;

  /// Accepts the enum as a name ("Verified") or a number (0, 1, 2).
  static ReviewState parse(Object? v) {
    final s = v?.toString().toLowerCase() ?? '';
    if (s == '1' || s.startsWith('verif') || s.startsWith('approv')) return verified;
    if (s == '2' || s.startsWith('reject')) return rejected;
    return pending;
  }
}

/// One item of report.attachments from GET /api/crash-reports/{id}.
class Attachment {
  const Attachment({
    required this.id,
    required this.category,
    required this.fileName,
    required this.contentType,
    required this.sizeBytes,
    required this.review,
    required this.rejectionReason,
    required this.createdAt,
  });

  final String id;
  final String category; // name or number, as the API sends it
  final String fileName;
  final String contentType;
  final int sizeBytes;
  final ReviewState review;
  final String? rejectionReason;
  final DateTime? createdAt;

  bool get isImage => contentType.startsWith('image/');
  bool get isSignature => category.toLowerCase().contains('signature');
  /// A real drawn sketch (PNG from the sketch pad). A JPEG photo filed as AccidentSketch is treated as evidence.
  bool get isSketch => category == 'AccidentSketch' && contentType == 'image/png';

  /// Readable category: the matching label, else the API name split into words.
  String get categoryLabel {
    for (final c in EvidenceCategory.values) {
      if (c.apiName.toLowerCase() == category.toLowerCase()) return c.label;
    }
    if (int.tryParse(category) != null) return isImage ? 'Photo' : 'Document';
    return category.replaceAllMapped(RegExp(r'(?<=[a-z])([A-Z])'), (m) => ' ${m[1]}');
  }

  String get sizeLabel {
    if (sizeBytes >= 1024 * 1024) return '${(sizeBytes / (1024 * 1024)).toStringAsFixed(1)} MB';
    return '${(sizeBytes / 1024).ceil()} KB';
  }

  factory Attachment.fromJson(Map<String, dynamic> j) => Attachment(
        id: j['id'].toString(),
        category: j['category']?.toString() ?? '',
        fileName: j['originalFileName'] as String? ?? 'file',
        contentType: j['contentType'] as String? ?? '',
        sizeBytes: (j['fileSizeBytes'] as num?)?.toInt() ?? 0,
        review: ReviewState.parse(j['reviewStatus']),
        rejectionReason: j['rejectionReason'] as String?,
        createdAt: j['createdAtUtc'] == null ? null : DateTime.tryParse(j['createdAtUtc'].toString()),
      );
}
