import 'package:flutter/material.dart';
import '../../core/theme.dart';
import '../../features/crash_reports/report_models.dart';

class StatusPill extends StatelessWidget {
  const StatusPill(this.status, {super.key});
  final ReportStatus status;

  @override
  Widget build(BuildContext context) {
    // Officers think in Draft / Submitted: New and Incomplete both show as an amber "Draft".
    final draft = status.isEditable;
    final color = draft ? CrColors.amberInk : status.color;
    final label = draft ? 'Draft' : status.label;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.10),
        borderRadius: BorderRadius.circular(20),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 6,
            height: 6,
            decoration: BoxDecoration(color: color, shape: BoxShape.circle),
          ),
          const SizedBox(width: 6),
          Text(
            label,
            style: TextStyle(color: color, fontSize: 12, fontWeight: FontWeight.w600),
          ),
        ],
      ),
    );
  }
}
