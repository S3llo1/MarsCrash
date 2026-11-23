import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import '../auth/auth_controller.dart';
import 'report_models.dart';
import 'reports_repository.dart';

class ReportsScreen extends ConsumerWidget {
  const ReportsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final user = ref.watch(authProvider).user;
    final filter = ref.watch(reportFilterProvider);
    final reports = ref.watch(reportsProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Crash reports'),
        actions: [
          PopupMenuButton<String>(
            tooltip: 'Account',
            icon: CircleAvatar(
              radius: 16,
              backgroundColor: Colors.white,
              child: Text(
                (user?.initials.isNotEmpty ?? false) ? user!.initials : '?',
                style: const TextStyle(color: CrColors.accent, fontSize: 12, fontWeight: FontWeight.w700),
              ),
            ),
            onSelected: (value) {
              if (value == 'logout') ref.read(authProvider.notifier).logout();
            },
            itemBuilder: (context) => [
              PopupMenuItem(enabled: false, child: Text(user?.displayName ?? '')),
              const PopupMenuDivider(),
              const PopupMenuItem(value: 'logout', child: Text('Sign out')),
            ],
          ),
          const SizedBox(width: 8),
        ],
      ),
      body: Column(
        children: [
          _FilterBar(selected: filter, onSelected: (s) => ref.read(reportFilterProvider.notifier).set(s)),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () => ref.refresh(reportsProvider.future),
              child: reports.when(
                loading: () => const Center(child: CircularProgressIndicator()),
                error: (e, _) => _Message(
                  icon: Icons.cloud_off,
                  text: e.toString(),
                  action: TextButton(onPressed: () => ref.invalidate(reportsProvider), child: const Text('Retry')),
                ),
                data: (items) => items.isEmpty
                    ? const _Message(icon: Icons.inbox_outlined, text: 'No crash reports yet.')
                    : ListView.separated(
                        physics: const AlwaysScrollableScrollPhysics(),
                        padding: const EdgeInsets.fromLTRB(12, 4, 12, 88),
                        itemCount: items.length,
                        separatorBuilder: (_, _) => const SizedBox(height: 8),
                        itemBuilder: (context, i) => _ReportCard(report: items[i]),
                      ),
              ),
            ),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        backgroundColor: CrColors.accent,
        foregroundColor: Colors.white,
        icon: const Icon(Icons.add),
        label: const Text('New report'),
        onPressed: () => ScaffoldMessenger.of(context)
            .showSnackBar(const SnackBar(content: Text('New report: next step'))),
      ),
    );
  }
}

class _FilterBar extends StatelessWidget {
  const _FilterBar({required this.selected, required this.onSelected});
  final ReportStatus? selected;
  final ValueChanged<ReportStatus?> onSelected;

  @override
  Widget build(BuildContext context) {
    Widget chip(String label, ReportStatus? value) => Padding(
          padding: const EdgeInsets.only(right: 8),
          child: ChoiceChip(
            label: Text(label),
            selected: selected == value,
            onSelected: (_) => onSelected(value),
            selectedColor: CrColors.accent,
            labelStyle: TextStyle(color: selected == value ? Colors.white : CrColors.ink),
            showCheckmark: false,
            side: const BorderSide(color: CrColors.boxBorder),
          ),
        );

    return SizedBox(
      height: 56,
      child: ListView(
        scrollDirection: Axis.horizontal,
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
        children: [
          chip('All', null),
          for (final s in ReportStatus.values) chip(s.label, s),
        ],
      ),
    );
  }
}

class _ReportCard extends StatelessWidget {
  const _ReportCard({required this.report});
  final CrashReportSummary report;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final r = report;

    return Card(
      margin: EdgeInsets.zero,
      color: Colors.white,
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(8),
        side: const BorderSide(color: CrColors.line),
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(8),
        onTap: () => ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text('${r.marsId}: sections screen is next'))),
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Text(
                      r.marsId,
                      style: text.titleMedium?.copyWith(fontFamily: 'monospace', fontWeight: FontWeight.w700),
                    ),
                  ),
                  _StatusPill(r.status),
                ],
              ),
              if (r.paperBookBarcode != null && r.paperBookBarcode!.isNotEmpty) ...[
                const SizedBox(height: 2),
                Text('Book ${r.paperBookBarcode}', style: text.bodySmall?.copyWith(color: Colors.black54)),
              ],
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(
                    child: ClipRRect(
                      borderRadius: BorderRadius.circular(4),
                      child: LinearProgressIndicator(
                        value: r.progress,
                        minHeight: 6,
                        backgroundColor: CrColors.paperDeep,
                        color: CrColors.accent,
                      ),
                    ),
                  ),
                  const SizedBox(width: 10),
                  Text('${r.savedSections}/${r.totalSections} sections', style: text.bodySmall),
                ],
              ),
              const SizedBox(height: 10),
              Row(
                children: [
                  const Icon(Icons.update, size: 14, color: Colors.black45),
                  const SizedBox(width: 4),
                  Text(formatDateTime(r.updatedAt), style: text.bodySmall?.copyWith(color: Colors.black54)),
                  const Spacer(),
                  if (r.status.isEditable && r.expiresAt != null) ...[
                    const Icon(Icons.timer_outlined, size: 14, color: CrColors.warning),
                    const SizedBox(width: 4),
                    Text('Expires ${formatDateTime(r.expiresAt!)}',
                        style: text.bodySmall?.copyWith(color: CrColors.warning)),
                  ],
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _StatusPill extends StatelessWidget {
  const _StatusPill(this.status);
  final ReportStatus status;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 3),
      decoration: BoxDecoration(
        color: status.color.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: status.color.withValues(alpha: 0.5)),
      ),
      child: Text(status.label,
          style: TextStyle(color: status.color, fontSize: 12, fontWeight: FontWeight.w600)),
    );
  }
}

class _Message extends StatelessWidget {
  const _Message({required this.icon, required this.text, this.action});
  final IconData icon;
  final String text;
  final Widget? action;

  @override
  Widget build(BuildContext context) {
    // ListView so pull-to-refresh still works on empty/error states.
    return ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.all(32),
      children: [
        const SizedBox(height: 60),
        Icon(icon, size: 48, color: Colors.black38),
        const SizedBox(height: 12),
        Text(text, textAlign: TextAlign.center),
        if (action != null) Center(child: action),
      ],
    );
  }
}
