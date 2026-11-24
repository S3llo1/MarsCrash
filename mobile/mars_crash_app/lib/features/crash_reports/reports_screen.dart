import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import '../../shared/widgets/skeleton.dart';
import '../auth/auth_controller.dart';
import '../auth/auth_models.dart';
import '../scan/disc_info.dart';
import 'report_models.dart';
import 'reports_repository.dart';

const _weekdays = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

class ReportsScreen extends ConsumerWidget {
  const ReportsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final user = ref.watch(authProvider).user;
    final filter = ref.watch(reportFilterProvider);
    final reports = ref.watch(reportsProvider);
    final all = reports.value ?? const <CrashReportSummary>[];

    final drafts = all.where((r) => r.status.isEditable).toList()
      ..sort((a, b) => b.updatedAt.compareTo(a.updatedAt));
    final current = drafts.isEmpty ? null : drafts.first;

    Future<void> scanDisc() async {
      final disc = await context.push<DiscInfo>('/scan');
      if (disc != null && context.mounted) context.push('/reports/new', extra: disc);
    }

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
                current: current,
                onProfile: () => _showProfile(context, ref, user),
                onResume: (r) => context.push('/reports/${r.id}/capture'),
              ),
            ),
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 18, 20, 0),
                child: Row(
                  children: [
                    _QuickAction(
                      icon: Icons.add_rounded,
                      label: 'New report',
                      onTap: () => context.push('/reports/new'),
                    ),
                    const SizedBox(width: 10),
                    _QuickAction(icon: Icons.qr_code_scanner_rounded, label: 'Scan disc', onTap: scanDisc),
                  ],
                ),
              ),
            ),
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 22, 20, 12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('My reports', style: TextStyle(fontSize: 17, fontWeight: FontWeight.w700)),
                    const SizedBox(height: 12),
                    _Segmented(all: all, selected: filter, onSelected: ref.read(reportFilterProvider.notifier).set),
                  ],
                ),
              ),
            ),
            ...reports.when(
              loading: () => [
                SliverPadding(
                  padding: const EdgeInsets.symmetric(horizontal: 20),
                  sliver: SliverList.separated(
                    itemCount: 4,
                    separatorBuilder: (_, _) => const SizedBox(height: 10),
                    itemBuilder: (_, _) => const _RowSkeleton(),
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
                final visible = items.where(filter.includes).toList()
                  ..sort((a, b) => b.updatedAt.compareTo(a.updatedAt));
                if (visible.isEmpty) {
                  return [
                    SliverFillRemaining(
                      hasScrollBody: false,
                      child: _EmptyState(
                        icon: Icons.description_outlined,
                        title: items.isEmpty ? 'No reports yet' : 'Nothing here',
                        message: items.isEmpty ? 'Tap + to capture your first CR1.' : 'No reports in this group.',
                      ),
                    ),
                  ];
                }
                return [
                  SliverPadding(
                    padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
                    sliver: SliverList.separated(
                      itemCount: visible.length,
                      separatorBuilder: (_, _) => const SizedBox(height: 10),
                      itemBuilder: (context, i) => _ReportRow(
                        report: visible[i],
                        onTap: () {
                          final r = visible[i];
                          if (r.status.isEditable) {
                            context.push('/reports/${r.id}/capture');
                          } else {
                            ScaffoldMessenger.of(context).showSnackBar(
                              SnackBar(content: Text('${r.marsId} is ${r.status.label.toLowerCase()} and read-only.')),
                            );
                          }
                        },
                      ),
                    ),
                  ),
                ];
              },
            ),
          ],
        ),
      ),
      bottomNavigationBar: _BottomBar(
        onNew: () => context.push('/reports/new'),
        onProfile: () => _showProfile(context, ref, user),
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

// ───────────────────────── Header + continue draft ─────────────────────────

class _Header extends StatelessWidget {
  const _Header({required this.user, required this.current, required this.onProfile, required this.onResume});
  final AuthUser? user;
  final CrashReportSummary? current;
  final VoidCallback onProfile;
  final ValueChanged<CrashReportSummary> onResume;

  @override
  Widget build(BuildContext context) {
    final now = DateTime.now();
    final date = '${_weekdays[now.weekday - 1]}, ${now.day} ${_months[now.month - 1]}';
    final name = user?.firstName.isNotEmpty == true ? user!.firstName : 'Officer';

    return Container(
      color: CrColors.deep,
      child: SafeArea(
        bottom: false,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(20, 16, 20, 20),
          child: Column(
            children: [
              Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(date, style: const TextStyle(fontSize: 13, color: CrColors.mint)),
                        const SizedBox(height: 2),
                        Text('${greeting()}, $name',
                            style: const TextStyle(fontSize: 24, fontWeight: FontWeight.w700, color: Colors.white)),
                      ],
                    ),
                  ),
                  Semantics(
                    button: true,
                    label: 'Profile',
                    child: InkWell(
                      onTap: onProfile,
                      customBorder: const CircleBorder(),
                      child: CircleAvatar(
                        radius: 22,
                        backgroundColor: Colors.white,
                        child: Text(
                          (user?.initials.isNotEmpty ?? false) ? user!.initials : '?',
                          style: const TextStyle(color: CrColors.deep, fontWeight: FontWeight.w700),
                        ),
                      ),
                    ),
                  ),
                ],
              ),
              if (current != null) ...[
                const SizedBox(height: 18),
                _ContinueCard(report: current!, onResume: () => onResume(current!)),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _ContinueCard extends StatelessWidget {
  const _ContinueCard({required this.report, required this.onResume});
  final CrashReportSummary report;
  final VoidCallback onResume;

  @override
  Widget build(BuildContext context) {
    final r = report;
    final total = r.totalSections == 0 ? 7 : r.totalSections;
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(20)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                decoration: BoxDecoration(color: CrColors.amberSoft, borderRadius: BorderRadius.circular(6)),
                child: const Text('CONTINUE DRAFT',
                    style: TextStyle(fontSize: 11, fontWeight: FontWeight.w700, letterSpacing: 1, color: CrColors.amberInk)),
              ),
              const Spacer(),
              if (r.expiresAt != null)
                Text(expiresIn(r.expiresAt!),
                    style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: CrColors.amberInk)),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(r.marsId, style: mono(size: 20)),
                    const SizedBox(height: 2),
                    Text('${r.savedSections} of $total sections saved',
                        style: const TextStyle(fontSize: 13, color: CrColors.muted)),
                  ],
                ),
              ),
              FilledButton(
                style: FilledButton.styleFrom(
                  minimumSize: const Size(0, 44),
                  padding: const EdgeInsets.symmetric(horizontal: 20),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
                ),
                onPressed: onResume,
                child: const Text('Resume'),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              for (var i = 0; i < total; i++) ...[
                if (i > 0) const SizedBox(width: 4),
                Expanded(
                  child: Container(
                    height: 6,
                    decoration: BoxDecoration(
                      color: i < r.savedSections ? CrColors.accent : const Color(0xFFE1E8DB),
                      borderRadius: BorderRadius.circular(3),
                    ),
                  ),
                ),
              ],
            ],
          ),
        ],
      ),
    );
  }
}

// ───────────────────────── Quick actions & filter ─────────────────────────

class _QuickAction extends StatelessWidget {
  const _QuickAction({required this.icon, required this.label, required this.onTap});
  final IconData icon;
  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Expanded(
      child: Material(
        color: Colors.white,
        borderRadius: BorderRadius.circular(18),
        child: InkWell(
          borderRadius: BorderRadius.circular(18),
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.all(14),
            child: Row(
              children: [
                Container(
                  width: 40,
                  height: 40,
                  decoration: BoxDecoration(color: CrColors.accentSoft, borderRadius: BorderRadius.circular(12)),
                  child: Icon(icon, color: CrColors.accent, size: 22),
                ),
                const SizedBox(width: 12),
                Expanded(child: Text(label, style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600))),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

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
      height: 44,
      padding: const EdgeInsets.all(3),
      decoration: BoxDecoration(color: CrColors.segment, borderRadius: BorderRadius.circular(12)),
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
                      borderRadius: BorderRadius.circular(9),
                      boxShadow: [BoxShadow(color: Colors.black.withValues(alpha: 0.06), blurRadius: 6, offset: const Offset(0, 2))],
                    ),
                  ),
                ),
              Row(
                children: [
                  for (final g in segments)
                    Expanded(
                      child: Semantics(
                        button: true,
                        selected: selected == g,
                        child: GestureDetector(
                          behavior: HitTestBehavior.opaque,
                          onTap: () => onSelected(g),
                          child: Center(
                            child: Text(
                              '${g.shortLabel} ${all.where(g.includes).length}',
                              style: TextStyle(
                                fontSize: 13,
                                fontWeight: selected == g ? FontWeight.w700 : FontWeight.w500,
                                color: selected == g ? CrColors.ink : CrColors.label,
                              ),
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

// ───────────────────────── Rows ─────────────────────────

class _ReportRow extends StatelessWidget {
  const _ReportRow({required this.report, required this.onTap});
  final CrashReportSummary report;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final r = report;
    final subtitle = [
      if (r.paperBookBarcode?.isNotEmpty == true) 'Book ${r.paperBookBarcode}',
      relativeTime(r.updatedAt),
    ].join(' · ');

    Widget badge;
    if (r.status.isEditable) {
      badge = Container(
        width: 44,
        height: 44,
        decoration: BoxDecoration(color: CrColors.amberSoft, borderRadius: BorderRadius.circular(14)),
        alignment: Alignment.center,
        child: Text('${r.savedSections}/${r.totalSections}', style: mono(size: 13, color: CrColors.amberInk)),
      );
    } else {
      final ok = r.status == ReportStatus.submitted;
      badge = Container(
        width: 44,
        height: 44,
        decoration: BoxDecoration(
          color: ok ? CrColors.accentSoft : const Color(0xFFF1F1EF),
          borderRadius: BorderRadius.circular(14),
        ),
        child: Icon(ok ? Icons.check_rounded : Icons.block_rounded,
            color: ok ? CrColors.accent : r.status.color, size: 22),
      );
    }

    final statusColor = r.status.isEditable ? CrColors.amberInk : r.status.color;

    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Row(
            children: [
              badge,
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(r.marsId, style: mono(size: 15)),
                    const SizedBox(height: 2),
                    Text(subtitle, style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                  ],
                ),
              ),
              Column(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Text(r.status.isEditable ? 'Draft' : r.status.label,
                      style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: statusColor)),
                  if (r.isExpiringSoon) ...[
                    const SizedBox(height: 2),
                    Text(expiresIn(r.expiresAt!),
                        style: const TextStyle(fontSize: 11, color: CrColors.amberInk)),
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

class _RowSkeleton extends StatelessWidget {
  const _RowSkeleton();

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(18)),
      child: const Row(
        children: [
          Skeleton(width: 44, height: 44, radius: 14),
          SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [Skeleton(width: 150, height: 15), SizedBox(height: 8), Skeleton(width: 100, height: 11)],
            ),
          ),
          Skeleton(width: 56, height: 12),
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
    return Padding(
      padding: const EdgeInsets.fromLTRB(32, 8, 32, 40),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Container(
            padding: const EdgeInsets.all(18),
            decoration: const BoxDecoration(color: CrColors.accentSoft, shape: BoxShape.circle),
            child: Icon(icon, size: 34, color: CrColors.accent),
          ),
          const SizedBox(height: 14),
          Text(title, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w700)),
          const SizedBox(height: 6),
          Text(message, textAlign: TextAlign.center, style: const TextStyle(color: CrColors.muted)),
          if (action != null) ...[const SizedBox(height: 14), action!],
        ],
      ),
    );
  }
}

// ───────────────────────── Bottom bar ─────────────────────────

class _BottomBar extends StatelessWidget {
  const _BottomBar({required this.onNew, required this.onProfile});
  final VoidCallback onNew;
  final VoidCallback onProfile;

  @override
  Widget build(BuildContext context) {
    Widget item(IconData icon, String label, bool active, VoidCallback? onTap) => Expanded(
          child: InkWell(
            onTap: onTap,
            child: Padding(
              padding: const EdgeInsets.symmetric(vertical: 8),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(icon, color: active ? CrColors.accent : CrColors.muted),
                  const SizedBox(height: 3),
                  Text(label,
                      style: TextStyle(
                        fontSize: 11,
                        fontWeight: active ? FontWeight.w700 : FontWeight.w500,
                        color: active ? CrColors.accent : CrColors.muted,
                      )),
                ],
              ),
            ),
          ),
        );

    return Container(
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(top: BorderSide(color: CrColors.divider)),
      ),
      child: SafeArea(
        top: false,
        child: SizedBox(
          height: 64,
          child: Row(
            children: [
              item(Icons.description_rounded, 'Reports', true, null),
              Expanded(
                child: Center(
                  child: Transform.translate(
                    offset: const Offset(0, -14),
                    child: Material(
                      color: CrColors.accent,
                      elevation: 6,
                      shadowColor: CrColors.deep.withValues(alpha: 0.4),
                      borderRadius: BorderRadius.circular(18),
                      child: InkWell(
                        borderRadius: BorderRadius.circular(18),
                        onTap: onNew,
                        child: const SizedBox(
                          width: 56,
                          height: 56,
                          child: Icon(Icons.add_rounded, color: Colors.white, size: 28, semanticLabel: 'New report'),
                        ),
                      ),
                    ),
                  ),
                ),
              ),
              item(Icons.person_outline_rounded, 'Profile', false, onProfile),
            ],
          ),
        ),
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
            Text(user.displayName, style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w700)),
            const SizedBox(height: 2),
            Text(user.email, style: const TextStyle(color: CrColors.muted)),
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
                ),
                onPressed: onSignOut,
                icon: const Icon(Icons.logout_rounded),
                label: const Text('Sign out'),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
