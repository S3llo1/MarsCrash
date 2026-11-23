import 'package:flutter/material.dart';
import '../../core/theme.dart';

enum ReportStatus {
  newDraft('New', 'New', Color(0xFF475569)),
  incomplete('Incomplete', 'Incomplete', CrColors.warning),
  submitted('Submitted', 'Submitted', CrColors.accent),
  expired('Expired', 'Expired', Color(0xFF6B7280)),
  cancelled('Cancelled', 'Cancelled', CrColors.danger);

  const ReportStatus(this.apiName, this.label, this.color);
  final String apiName; // value the API sends/accepts
  final String label;
  final Color color;

  bool get isEditable => this == newDraft || this == incomplete;

  static ReportStatus parse(String? value) =>
      values.firstWhere((s) => s.apiName == value, orElse: () => incomplete);
}

/// One row of GET /api/crash-reports.
class CrashReportSummary {
  const CrashReportSummary({
    required this.id,
    required this.marsId,
    required this.paperBookBarcode,
    required this.status,
    required this.createdAt,
    required this.updatedAt,
    required this.expiresAt,
    required this.savedSections,
    required this.totalSections,
  });

  final String id;
  final String marsId;
  final String? paperBookBarcode;
  final ReportStatus status;
  final DateTime createdAt;
  final DateTime updatedAt;
  final DateTime? expiresAt;
  final int savedSections;
  final int totalSections;

  double get progress => totalSections == 0 ? 0 : savedSections / totalSections;

  factory CrashReportSummary.fromJson(Map<String, dynamic> j) {
    DateTime? date(Object? v) => v == null ? null : DateTime.parse(v.toString());
    return CrashReportSummary(
      id: j['id'].toString(),
      marsId: j['marsId'] as String? ?? '',
      paperBookBarcode: j['paperBookBarcode'] as String?,
      status: ReportStatus.parse(j['status'] as String?),
      createdAt: date(j['createdAtUtc'])!,
      updatedAt: date(j['updatedAtUtc']) ?? date(j['createdAtUtc'])!,
      expiresAt: date(j['expiresAtUtc']),
      savedSections: (j['savedSections'] as num?)?.toInt() ?? 0,
      totalSections: (j['totalSections'] as num?)?.toInt() ?? 0,
    );
  }
}
