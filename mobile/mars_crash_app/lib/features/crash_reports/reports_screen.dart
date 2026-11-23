import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import '../../shared/widgets/skeleton.dart';
import '../../shared/widgets/status_pill.dart';
import '../auth/auth_controller.dart';
import '../auth/auth_models.dart';
import 'report_models.dart';
import 'reports_repository.dart';

class ReportsScreen extends ConsumerWidget {
  const ReportsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final user = ref.watch(authProvider).user;
    final filter = ref.watch(reportFilterProvider);
    final search = ref.watch(reportSearchProvider);
    final reports = ref.watch(reportsProvider);
    final all = reports.value ?? const <CrashReportSummary>[];

    return Scaffold(
      body: RefreshIndicator(
        color: CrColors.accent,
        onRefresh: () => ref.refresh(reportsProvider.future),
        child: CustomScrollView(
          physics: const AlwaysScrollableScrollPhysics(),
          slivers: [
            SliverToBoxAdapter(
              child: _Header(
                user: user,
                reports: reports.hasValue ? all : null,
                selected: filter,
                onSelect: (g) => ref.read(reportFilterProvider.notifier).set(filter == g ? ReportGroup.all : g),
                onAvatarTap: () => _showProfile(context, ref, user),
              ),
            ),
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(16, 16, 16, 0),
                child: _SearchField(onChanged: ref.read(reportSearchProvider.notifier).set),
              ),
            ),
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(16, 12, 16, 12),
                child: filter == ReportGroup.expiring
                    ? _ExpiringBanner(onClear: () => ref.read(reportFilterProvider.notifier).set(ReportGroup.all))
                    : _Segmented(
                        all: all,
                        selected: filter,
                        onSelected: ref.read(reportFilterProvider.notifier).set,
                      ),
              ),
            ),
            ...reports.when(
              loading: () => [
                SliverPadding(
                  padding: const EdgeInsets.symmetric(horizontal: 16),
                  sliver: SliverList.separated(
                    itemCount: 4,
                    separatorBuilder: (_, _) => const SizedBox(height: 12),
                    itemBuilder: (_, _) => const _CardSkeleton(),
                  ),
                ),
              ],
              error: (e, _) => [
                SliverFillRemaining(
                  hasScrollBody: false,
                  child: _EmptyState(
                    icon: Icons.cloud_off_rounded,
                    title: 'Could not load reports',
                    message: e.toString(),
                    action: FilledButton.tonal(
                      onPressed: () => ref.invalidate(reportsProvider),
                      child: const Text('Try again'),
                    ),
                  ),
                ),
              ],
              data: (items) {
                final visible = items
                    .where(filter.includes)
                    .where((r) => r.matches(search))
                    .toList();

                if (visible.isEmpty) {
                  return [
                    SliverFillRemaining(
                      hasScrollBody: false,
                      child: _EmptyState(
                        icon: items.isEmpty ? Icons.description_outlined : Icons.search_off_rounded,
                        title: items.isEmpty ? 'No reports yet' : 'No matches',
                        message: items.isEmpty
                            ? 'Tap New report to capture your first CR1.'
                            : 'Try a different MARS ID, book number or filter.',
                      ),
                    ),
                  ];
                }

                return [
                  SliverPadding(
                    padding: const EdgeInsets.fromLTRB(16, 0, 16, 100),
                    sliver: SliverList.separated(
                      itemCount: visible.length,
                      separatorBuilder: (_, _) => const SizedBox(height: 12),
                      itemBuilder: (context, i) => _ReportCard(report: visible[i]),
                    ),
                  ),
                ];
              },
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        elevation: 2,
        backgroundColor: CrColors.accent,
        foregroundColor: Colors.white,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        icon: const Icon(Icons.add_rounded),
        label: const Text('New report', style: TextStyle(fontWeight: FontWeight.w600)),
        onPressed: () => ScaffoldMessenger.of(context)
            .showSnackBar(const SnackBar(content: Text('New report is the next step'))),
      ),
    );
  }

  void _showProfile(BuildContext context, WidgetRef ref, AuthUser? user) {
    if (user == null) return;
    showModalBottomSheet<void>(
      context: context,
      builder: (sheetContext) => _ProfileSheet(
        user: user,
        onSignOut: () {
          Navigator.pop(sheetContext);
          ref.read(authProvider.notifier).logout();
        },
      ),
    );
  }
}

// ───────────────────────── Header ─────────────────────────

class _Header extends StatelessWidget {
  const _Header({
    required this.user,
    required this.reports,
    required this.selected,
    required this.onSelect,
    required this.onAvatarTap,
  });
  final AuthUser? user;
  final List<CrashReportSummary>? reports; // null while loading
  final ReportGroup selected;
  final ValueChanged<ReportGroup> onSelect;
  final VoidCallback onAvatarTap;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final r = reports;
    String count(ReportGroup g) => r == null ? '–' : r.where(g.includes).length.toString();

    return Container(
      decoration: const BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [CrColors.accent, CrColors.accentDark],
        ),
        borderRadius: BorderRadius.vertical(bottom: Radius.circular(28)),
      ),
      child: SafeArea(
        bottom: false,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(20, 12, 20, 22),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(greeting(), style: text.bodyMedium?.copyWith(color: Colors.white70)),
                        const SizedBox(height: 2),
                        Text(
                          user?.firstName.isNotEmpty == true ? user!.firstName : 'Officer',
                          style: text.headlineSmall?.copyWith(color: Colors.white, fontWeight: FontWeight.w700),
                        ),
                      ],
                    ),
                  ),
                  InkWell(
                    onTap: onAvatarTap,
                    customBorder: const CircleBorder(),
                    child: CircleAvatar(
                      radius: 22,
                      backgroundColor: Colors.white.withValues(alpha: 0.15),
                      child: Text(
                        (user?.initials.isNotEmpty ?? false) ? user!.initials : '?',
                        style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w700),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 20),
              Row(
                children: [
                  _StatTile(
                    label: 'Drafts',
                    value: count(ReportGroup.drafts),
                    icon: Icons.edit_note_rounded,
                    selected: selected == ReportGroup.drafts,
                    onTap: () => onSelect(ReportGroup.drafts),
                  ),
                  const SizedBox(width: 10),
                  _StatTile(
                    label: 'Submitted',
                    value: count(ReportGroup.submitted),
                    icon: Icons.task_alt_rounded,
                    selected: selected == ReportGroup.submitted,
                    onTap: () => onSelect(ReportGroup.submitted),
                  ),
                  const SizedBox(width: 10),
                  _StatTile(
                    label: 'Expiring',
                    value: count(ReportGroup.expiring),
                    icon: Icons.timer_outlined,
                    highlight: r != null && r.any((x) => x.isExpiringSoon),
                    selected: selected == ReportGroup.expiring,
                    onTap: () => onSelect(ReportGroup.expiring),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _StatTile extends StatelessWidget {
  const _StatTile({
    required this.label,
    required this.value,
    required this.icon,
    required this.selected,
    required this.onTap,
    this.highlight = false,
  });
  final String label;
  final String value;
  final IconData icon;
  final bool selected;
  final VoidCallback onTap;
  final bool highlight;

  @override
  Widget build(BuildContext context) {
    const amber = Color(0xFFF5B66B);
    final borderColor = selected
        ? Colors.white
        : highlight
            ? amber
            : Colors.white.withValues(alpha: 0.12);

    return Expanded(
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 200),
        decoration: BoxDecoration(
          color: Colors.white.withValues(alpha: selected ? 0.22 : 0.10),
          borderRadius: BorderRadius.circular(16),
          border: Border.all(color: borderColor, width: selected ? 1.4 : 1),
        ),
        child: Material(
          type: MaterialType.transparency,
          child: InkWell(
            borderRadius: BorderRadius.circular(16),
            onTap: onTap,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(12, 12, 12, 10),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Icon(icon, size: 18, color: highlight && !selected ? amber : Colors.white70),
                  const SizedBox(height: 8),
                  Text(value, style: const TextStyle(color: Colors.white, fontSize: 22, fontWeight: FontWeight.w700)),
                  Text(label, style: const TextStyle(color: Colors.white70, fontSize: 12)),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

// ───────────────────────── Search & filters ─────────────────────────

class _SearchField extends StatelessWidget {
  const _SearchField({required this.onChanged});
  final ValueChanged<String> onChanged;

  @override
  Widget build(BuildContext context) {
    return Container(
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(14),
        boxShadow: [BoxShadow(color: Colors.black.withValues(alpha: 0.04), blurRadius: 12, offset: const Offset(0, 4))],
      ),
      child: TextField(
        onChanged: onChanged,
        textInputAction: TextInputAction.search,
        decoration: InputDecoration(
          hintText: 'Search MARS ID or book number',
          prefixIcon: const Icon(Icons.search_rounded),
          fillColor: Colors.white,
          border: OutlineInputBorder(borderRadius: BorderRadius.circular(14), borderSide: BorderSide.none),
          enabledBorder: OutlineInputBorder(borderRadius: BorderRadius.circular(14), borderSide: BorderSide.none),
        ),
      ),
    );
  }
}

/// Sliding segmented control: All · Drafts · Submitted · Closed. Always fits the width.
class _Segmented extends StatelessWidget {
  const _Segmented({required this.all, required this.selected, required this.onSelected});
  final List<CrashReportSummary> all;
  final ReportGroup selected;
  final ValueChanged<ReportGroup> onSelected;

  @override
  Widget build(BuildContext context) {
    const segments = ReportGroup.segments;
    final index = segments.indexOf(selected);

    return Container(
      height: 46,
      padding: const EdgeInsets.all(4),
      decoration: BoxDecoration(
        color: const Color(0xFFE7ECE2),
        borderRadius: BorderRadius.circular(14),
      ),
      child: LayoutBuilder(
        builder: (context, box) {
          final w = box.maxWidth / segments.length;
          return Stack(
            children: [
              if (index >= 0)
                AnimatedPositioned(
                  duration: const Duration(milliseconds: 240),
                  curve: Curves.easeOutCubic,
                  left: index * w,
                  top: 0,
                  bottom: 0,
                  width: w,
                  child: Container(
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(10),
                      boxShadow: [
                        BoxShadow(color: Colors.black.withValues(alpha: 0.08), blurRadius: 8, offset: const Offset(0, 2)),
                      ],
                    ),
                  ),
                ),
              Row(
                children: [
                  for (final g in segments)
                    Expanded(
                      child: GestureDetector(
                        behavior: HitTestBehavior.opaque,
                        onTap: () => onSelected(g),
                        child: Center(
                          child: AnimatedDefaultTextStyle(
                            duration: const Duration(milliseconds: 200),
                            style: TextStyle(
                              fontSize: 13,
                              fontWeight: selected == g ? FontWeight.w700 : FontWeight.w500,
                              color: selected == g ? CrColors.ink : CrColors.muted,
                            ),
                            child: Row(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                Text(g.label),
                                if (all.where(g.includes).isNotEmpty) ...[
                                  const SizedBox(width: 4),
                                  Text(
                                    '${all.where(g.includes).length}',
                                    style: TextStyle(
                                      fontSize: 11,
                                      fontWeight: FontWeight.w600,
                                      color: selected == g ? CrColors.accent : CrColors.muted,
                                    ),
                                  ),
                                ],
                              ],
                            ),
                          ),
                        ),
                      ),
                    ),
                ],
              ),
            ],
          );
        },
      ),
    );
  }
}

class _ExpiringBanner extends StatelessWidget {
  const _ExpiringBanner({required this.onClear});
  final VoidCallback onClear;

  @override
  Widget build(BuildContext context) {
    return Container(
      height: 46,
      padding: const EdgeInsets.only(left: 14, right: 4),
      decoration: BoxDecoration(
        color: const Color(0xFFFDF1E3),
        borderRadius: BorderRadius.circular(14),
      ),
      child: Row(
        children: [
          const Icon(Icons.timer_outlined, size: 18, color: CrColors.warning),
          const SizedBox(width: 8),
          const Expanded(
            child: Text('Drafts expiring within 24 hours',
                style: TextStyle(color: CrColors.warning, fontWeight: FontWeight.w600, fontSize: 13)),
          ),
          TextButton(onPressed: onClear, child: const Text('Clear')),
        ],
      ),
    );
  }
}

// ───────────────────────── Report card ─────────────────────────

class _ReportCard extends StatelessWidget {
  const _ReportCard({required this.report});
  final CrashReportSummary report;

  @override
  Widget build(BuildContext context) {
    final r = report;
    final text = Theme.of(context).textTheme;

    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(18),
      shadowColor: Colors.black.withValues(alpha: 0.06),
      elevation: 2,
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: () => ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text('${r.marsId}: sections screen is next'))),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            children: [
              Row(
                children: [
                  _ProgressRing(saved: r.savedSections, total: r.totalSections, color: r.status.color),
                  const SizedBox(width: 14),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(r.marsId,
                            style: text.titleMedium?.copyWith(fontWeight: FontWeight.w700, letterSpacing: 0.3)),
                        const SizedBox(height: 2),
                        Text(
                          r.paperBookBarcode?.isNotEmpty == true ? 'Book ${r.paperBookBarcode}' : 'No paper book',
                          style: text.bodySmall?.copyWith(color: CrColors.muted),
                        ),
                      ],
                    ),
                  ),
                  StatusPill(r.status),
                ],
              ),
              const SizedBox(height: 14),
              const Divider(height: 1, color: Color(0xFFEDF0EA)),
              const SizedBox(height: 12),
              Row(
                children: [
                  const Icon(Icons.schedule_rounded, size: 15, color: CrColors.muted),
                  const SizedBox(width: 6),
                  Text('Updated ${relativeTime(r.updatedAt)}',
                      style: text.bodySmall?.copyWith(color: CrColors.muted)),
                  const Spacer(),
                  if (r.status.isEditable && r.expiresAt != null)
                    _ExpiryChip(expiresAt: r.expiresAt!, urgent: r.isExpiringSoon)
                  else
                    const Icon(Icons.chevron_right_rounded, color: CrColors.muted),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _ProgressRing extends StatelessWidget {
  const _ProgressRing({required this.saved, required this.total, required this.color});
  final int saved;
  final int total;
  final Color color;

  @override
  Widget build(BuildContext context) {
    final value = total == 0 ? 0.0 : saved / total;
    return SizedBox(
      width: 48,
      height: 48,
      child: Stack(
        alignment: Alignment.center,
        children: [
          SizedBox.expand(
            child: CircularProgressIndicator(
              value: value,
              strokeWidth: 4,
              strokeCap: StrokeCap.round,
              backgroundColor: CrColors.accentSoft,
              color: color,
            ),
          ),
          Text('$saved/$total', style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w700)),
        ],
      ),
    );
  }
}

class _ExpiryChip extends StatelessWidget {
  const _ExpiryChip({required this.expiresAt, required this.urgent});
  final DateTime expiresAt;
  final bool urgent;

  @override
  Widget build(BuildContext context) {
    final color = urgent ? CrColors.warning : CrColors.muted;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.08),
        borderRadius: BorderRadius.circular(8),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(Icons.timer_outlined, size: 14, color: color),
          const SizedBox(width: 4),
          Text(expiresIn(expiresAt), style: TextStyle(color: color, fontSize: 12, fontWeight: FontWeight.w600)),
        ],
      ),
    );
  }
}

class _CardSkeleton extends StatelessWidget {
  const _CardSkeleton();

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(18)),
      child: const Row(
        children: [
          Skeleton(width: 48, height: 48, radius: 24),
          SizedBox(width: 14),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Skeleton(width: 150, height: 16),
                SizedBox(height: 8),
                Skeleton(width: 90, height: 12),
              ],
            ),
          ),
          Skeleton(width: 70, height: 22, radius: 12),
        ],
      ),
    );
  }
}

class _EmptyState extends StatelessWidget {
  const _EmptyState({required this.icon, required this.title, required this.message, this.action});
  final IconData icon;
  final String title;
  final String message;
  final Widget? action;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return Padding(
      padding: const EdgeInsets.fromLTRB(32, 24, 32, 100),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Container(
            padding: const EdgeInsets.all(18),
            decoration: const BoxDecoration(color: CrColors.accentSoft, shape: BoxShape.circle),
            child: Icon(icon, size: 36, color: CrColors.accent),
          ),
          const SizedBox(height: 16),
          Text(title, style: text.titleMedium?.copyWith(fontWeight: FontWeight.w700)),
          const SizedBox(height: 6),
          Text(message, textAlign: TextAlign.center, style: text.bodyMedium?.copyWith(color: CrColors.muted)),
          if (action != null) ...[const SizedBox(height: 16), action!],
        ],
      ),
    );
  }
}

// ───────────────────────── Profile sheet ─────────────────────────

class _ProfileSheet extends StatelessWidget {
  const _ProfileSheet({required this.user, required this.onSignOut});
  final AuthUser user;
  final VoidCallback onSignOut;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(24, 0, 24, 16),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            CircleAvatar(
              radius: 32,
              backgroundColor: CrColors.accentSoft,
              child: Text(user.initials,
                  style: const TextStyle(color: CrColors.accent, fontSize: 20, fontWeight: FontWeight.w700)),
            ),
            const SizedBox(height: 12),
            Text(user.displayName, style: text.titleLarge?.copyWith(fontWeight: FontWeight.w700)),
            const SizedBox(height: 2),
            Text(user.email, style: text.bodyMedium?.copyWith(color: CrColors.muted)),
            const SizedBox(height: 12),
            Wrap(
              spacing: 6,
              runSpacing: 6,
              alignment: WrapAlignment.center,
              children: [
                for (final role in user.roles)
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                    decoration: BoxDecoration(color: CrColors.accentSoft, borderRadius: BorderRadius.circular(20)),
                    child: Text(role,
                        style: const TextStyle(color: CrColors.accent, fontSize: 12, fontWeight: FontWeight.w600)),
                  ),
              ],
            ),
            const SizedBox(height: 24),
            SizedBox(
              width: double.infinity,
              child: OutlinedButton.icon(
                style: OutlinedButton.styleFrom(
                  foregroundColor: CrColors.danger,
                  side: const BorderSide(color: Color(0xFFE8C9C5)),
                  minimumSize: const Size.fromHeight(50),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
                ),
                onPressed: onSignOut,
                icon: const Icon(Icons.logout_rounded),
                label: const Text('Sign out', style: TextStyle(fontWeight: FontWeight.w600)),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
