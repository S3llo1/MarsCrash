import 'package:flutter/material.dart';
import '../../core/theme.dart';

enum ReportStatus {
  newDraft('New', 'New', CrColors.slate),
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
    this.pendingSync = false,
    this.localOnly = false,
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
  final bool pendingSync; // has queued changes not yet on the server
  final bool localOnly; // created offline; no MARS ID yet

  String get displayId => marsId.isEmpty ? 'Pending MARS ID' : marsId;

  CrashReportSummary withPendingSync() => CrashReportSummary(
        id: id,
        marsId: marsId,
        paperBookBarcode: paperBookBarcode,
        status: status,
        createdAt: createdAt,
        updatedAt: updatedAt,
        expiresAt: expiresAt,
        savedSections: savedSections,
        totalSections: totalSections,
        pendingSync: true,
        localOnly: localOnly,
      );

  double get progress => totalSections == 0 ? 0 : savedSections / totalSections;

  /// Editable draft that expires within 24 hours.
  bool get isExpiringSoon =>
      status.isEditable &&
      expiresAt != null &&
      expiresAt!.toLocal().difference(DateTime.now()) < const Duration(hours: 24);

  bool matches(String query) {
    if (query.isEmpty) return true;
    final q = query.toLowerCase();
    return marsId.toLowerCase().contains(q) || (paperBookBarcode ?? '').toLowerCase().contains(q);
  }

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

/// What the list shows. Segments: all, drafts, submitted, closed.
/// "expiring" is reached from the header tile.
enum ReportGroup {
  all('All'),
  drafts('Drafts'),
  submitted('Submitted'),
  closed('Closed'),
  expiring('Expiring');

  const ReportGroup(this.label);
  final String label;

  static const segments = [all, drafts, submitted, closed];

  String get shortLabel => this == submitted ? 'Sent' : label;

  bool includes(CrashReportSummary r) => switch (this) {
        ReportGroup.all => true,
        ReportGroup.drafts => r.status.isEditable,
        ReportGroup.submitted => r.status == ReportStatus.submitted,
        ReportGroup.closed => r.status == ReportStatus.expired || r.status == ReportStatus.cancelled,
        ReportGroup.expiring => r.isExpiringSoon,
      };
}
