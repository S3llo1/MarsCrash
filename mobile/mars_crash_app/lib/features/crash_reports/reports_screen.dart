import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import '../../shared/widgets/app_drawer.dart';
import '../../shared/widgets/skeleton.dart';
import '../../shared/widgets/status_pill.dart';
import '../auth/auth_controller.dart';
import '../auth/auth_models.dart';
import '../scan/disc_info.dart';
import '../sync/sync_controller.dart';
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
    final sync = ref.watch(syncProvider);

    Future<void> scanDisc() async {
      final disc = await context.push<DiscInfo>('/scan');
      if (disc != null && context.mounted) context.push('/reports/new', extra: disc);
    }

    return Scaffold(
      extendBody: true,
      endDrawer: const AppDrawer(),
      body: Builder(
        builder: (scaffoldContext) => RefreshIndicator(
        color: CrColors.accent,
        onRefresh: () => ref.refresh(serverReportsProvider.future),
        child: CustomScrollView(
          physics: const AlwaysScrollableScrollPhysics(),
          slivers: [
            SliverToBoxAdapter(
              child: _Header(
                user: user,
                reports: reports.hasValue ? all : null,
                onProfile: () => Scaffold.of(scaffoldContext).openEndDrawer(),
                onScan: scanDisc,
              ),
            ),
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 22, 20, 12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (sync.stuck.isNotEmpty) ...[
                      _StuckBanner(count: sync.stuck.length, onTap: () => context.push('/sync')),
                      const SizedBox(height: 18),
                    ],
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
                      onPressed: () => ref.invalidate(serverReportsProvider),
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
                    padding: const EdgeInsets.fromLTRB(20, 0, 20, 120),
                    sliver: SliverList.separated(
                      itemCount: visible.length,
                      separatorBuilder: (_, _) => const SizedBox(height: 12),
                      itemBuilder: (context, i) {
                        final r = visible[i];
                        final view = () => context.push('/reports/${r.id}/capture?view=1');
                        return r.status.isEditable
                            ? _DraftCard(
                                report: r,
                                stuck: sync.isStuckFor(r.id),
                                online: sync.online,
                                onView: view,
                                onContinue: () => context.push('/reports/${r.id}/capture'),
                              )
                            : _CompactCard(
                                report: r,
                                stuck: sync.isStuckFor(r.id),
                                online: sync.online,
                                onTap: view,
                              );
                      },
                    ),
                  ),
                ];
              },
            ),
          ],
        ),
        ),
      ),
      bottomNavigationBar: Builder(
        builder: (scaffoldContext) => _FloatingNav(
          queued: sync.jobs.length,
          stuck: sync.stuck.isNotEmpty,
          onSync: () => context.push('/sync'),
          onSearch: () => context.push('/search'),
          onNew: () => _showCreateSheet(context, scanDisc),
          onMenu: () => Scaffold.of(scaffoldContext).openEndDrawer(),
        ),
      ),
    );
  }

  void _showCreateSheet(BuildContext context, Future<void> Function() scanDisc) {
    showModalBottomSheet<void>(
      context: context,
      builder: (sheet) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(20, 0, 20, 12),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const Text('Start a crash report', style: TextStyle(fontSize: 19, fontWeight: FontWeight.w700)),
              const SizedBox(height: 4),
              const Text('Choose how to begin', style: TextStyle(color: CrColors.muted)),
              const SizedBox(height: 18),
              _CreateOption(
                icon: Icons.my_location_rounded,
                title: 'New report',
                subtitle: 'Use GPS to find the station',
                onTap: () {
                  Navigator.pop(sheet);
                  context.push('/reports/new');
                },
              ),
              const SizedBox(height: 10),
              _CreateOption(
                icon: Icons.qr_code_scanner_rounded,
                title: 'Scan licence disc',
                subtitle: 'Vehicle A is filled in for you',
                onTap: () {
                  Navigator.pop(sheet);
                  scanDisc();
                },
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _CreateOption extends StatelessWidget {
  const _CreateOption({required this.icon, required this.title, required this.subtitle, required this.onTap});
  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: CrColors.field,
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Row(
            children: [
              Container(
                width: 46,
                height: 46,
                decoration: BoxDecoration(color: CrColors.accent, borderRadius: BorderRadius.circular(14)),
                child: Icon(icon, color: Colors.white, size: 22),
              ),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
                    const SizedBox(height: 2),
                    Text(subtitle, style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                  ],
                ),
              ),
              const Icon(Icons.chevron_right_rounded, color: CrColors.muted),
            ],
          ),
        ),
      ),
    );
  }
}

// ───────────────────────── Header: greeting + weekly insights + overlapping actions ─────────────────────────

class _Header extends StatelessWidget {
  const _Header({
    required this.user,
    required this.reports,
    required this.onProfile,
    required this.onScan,
  });
  final AuthUser? user;
  final List<CrashReportSummary>? reports; // null while loading
  final VoidCallback onProfile;
  final VoidCallback onScan;

  @override
  Widget build(BuildContext context) {
    final now = DateTime.now();
    final date = '${_weekdays[now.weekday - 1]}, ${now.day} ${_months[now.month - 1]}';
    final name = user?.firstName.isNotEmpty == true ? user!.firstName : 'Officer';
    final insights = _Insights.from(reports);

    final topInset = MediaQuery.viewPaddingOf(context).top;

    return Container(
      width: double.infinity,
      decoration: const BoxDecoration(
        color: CrColors.deep,
        borderRadius: BorderRadius.vertical(bottom: Radius.circular(32)),
      ),
      clipBehavior: Clip.antiAlias,
      child: Stack(
        children: [
          // Quiet decorative rings
          Positioned(right: -70, top: -60, child: _Ring(size: 220)),
          Positioned(right: 40, top: 70 + topInset, child: _Ring(size: 90)),
          Padding(
            padding: EdgeInsets.fromLTRB(20, topInset + 14, 20, 22),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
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
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w700, color: Colors.white)),
                        ],
                      ),
                    ),
                    _GlassButton(icon: Icons.qr_code_scanner_rounded, label: 'Scan licence disc', onTap: onScan),
                    const SizedBox(width: 10),
                    Semantics(
                      button: true,
                      label: 'Profile',
                      child: InkWell(
                        onTap: onProfile,
                        customBorder: const CircleBorder(),
                        child: Container(
                          padding: const EdgeInsets.all(2),
                          decoration: BoxDecoration(
                            shape: BoxShape.circle,
                            border: Border.all(color: CrColors.mint.withValues(alpha: 0.5), width: 1.5),
                          ),
                          child: CircleAvatar(
                            radius: 20,
                            backgroundColor: Colors.white,
                            child: Text(
                              (user?.initials.isNotEmpty ?? false) ? user!.initials : '?',
                              style: const TextStyle(color: CrColors.deep, fontWeight: FontWeight.w700),
                            ),
                          ),
                        ),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 20),
                _InsightsPanel(insights: insights),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _GlassButton extends StatelessWidget {
  const _GlassButton({required this.icon, required this.label, required this.onTap});
  final IconData icon;
  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white.withValues(alpha: 0.10),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: BorderSide(color: Colors.white.withValues(alpha: 0.12)),
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(14),
        onTap: onTap,
        child: SizedBox(
          width: 44,
          height: 44,
          child: Icon(icon, color: Colors.white, size: 21, semanticLabel: label),
        ),
      ),
    );
  }
}

class _Ring extends StatelessWidget {
  const _Ring({required this.size});
  final double size;

  @override
  Widget build(BuildContext context) => IgnorePointer(
        child: Container(
          width: size,
          height: size,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            border: Border.all(color: Colors.white.withValues(alpha: 0.06), width: 18),
          ),
        ),
      );
}

/// Numbers for the header, worked out from the report list.
class _Insights {
  const _Insights({
    required this.loaded,
    required this.days,
    required this.perDay,
    required this.week,
    required this.today,
    required this.submittedWeek,
    required this.expiring,
    required this.completion,
  });

  final bool loaded;
  final List<DateTime> days; // last 7 days, oldest first
  final List<int> perDay; // reports created per day
  final int week;
  final int today;
  final int submittedWeek;
  final int expiring;
  final int? completion; // average % of sections saved on open drafts

  factory _Insights.from(List<CrashReportSummary>? reports) {
    final now = DateTime.now();
    final start = DateTime(now.year, now.month, now.day);
    final days = List.generate(7, (i) => start.subtract(Duration(days: 6 - i)));
    final r = reports ?? const <CrashReportSummary>[];

    bool sameDay(DateTime a, DateTime b) => a.year == b.year && a.month == b.month && a.day == b.day;
    final perDay = [for (final d in days) r.where((x) => sameDay(x.createdAt.toLocal(), d)).length];

    final drafts = r.where((x) => x.status.isEditable).toList();
    final completion = drafts.isEmpty
        ? null
        : (drafts.map((x) => x.progress).reduce((a, b) => a + b) / drafts.length * 100).round();

    return _Insights(
      loaded: reports != null,
      days: days,
      perDay: perDay,
      week: perDay.fold(0, (a, b) => a + b),
      today: perDay.last,
      submittedWeek: r
          .where((x) => x.status == ReportStatus.submitted && !x.updatedAt.toLocal().isBefore(days.first))
          .length,
      expiring: r.where((x) => x.isExpiringSoon).length,
      completion: completion,
    );
  }
}

class _InsightsPanel extends StatelessWidget {
  const _InsightsPanel({required this.insights});
  final _Insights insights;

  @override
  Widget build(BuildContext context) {
    final i = insights;
    String n(int v) => i.loaded ? '$v' : '–';
    final maxDay = i.perDay.fold(0, (a, b) => b > a ? b : a);
    const letters = ['M', 'T', 'W', 'T', 'F', 'S', 'S'];

    return Container(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 14),
      decoration: BoxDecoration(
        color: Colors.white.withValues(alpha: 0.07),
        borderRadius: BorderRadius.circular(22),
        border: Border.all(color: Colors.white.withValues(alpha: 0.10)),
      ),
      child: Column(
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('THIS WEEK',
                      style: TextStyle(fontSize: 11, letterSpacing: 1.2, fontWeight: FontWeight.w700, color: CrColors.mint)),
                  const SizedBox(height: 4),
                  Text(n(i.week), style: mono(size: 40, color: Colors.white).copyWith(height: 1)),
                  const SizedBox(height: 4),
                  Text(i.loaded ? '${i.today} captured today' : 'Loading…',
                      style: const TextStyle(fontSize: 12, color: CrColors.mint)),
                ],
              ),
              const SizedBox(width: 20),
              Expanded(
                child: SizedBox(
                  height: 70,
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      for (var d = 0; d < 7; d++)
                        Column(
                          mainAxisAlignment: MainAxisAlignment.end,
                          children: [
                            AnimatedContainer(
                              duration: const Duration(milliseconds: 500),
                              curve: Curves.easeOutCubic,
                              width: 12,
                              height: maxDay == 0 ? 6 : 6 + 40 * i.perDay[d] / maxDay,
                              decoration: BoxDecoration(
                                color: d == 6
                                    ? CrColors.scanGreen
                                    : Colors.white.withValues(alpha: i.perDay[d] > 0 ? 0.35 : 0.12),
                                borderRadius: BorderRadius.circular(6),
                              ),
                            ),
                            const SizedBox(height: 6),
                            Text(letters[i.days[d].weekday - 1],
                                style: TextStyle(
                                  fontSize: 10,
                                  fontWeight: d == 6 ? FontWeight.w700 : FontWeight.w500,
                                  color: d == 6 ? Colors.white : Colors.white54,
                                )),
                          ],
                        ),
                    ],
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 14),
          Container(height: 1, color: Colors.white.withValues(alpha: 0.10)),
          const SizedBox(height: 12),
          Row(
            children: [
              _MiniStat(label: 'Submitted · 7d', value: n(i.submittedWeek)),
              _MiniStat(
                label: 'Expiring · 24h',
                value: n(i.expiring),
                alert: i.expiring > 0,
              ),
              _MiniStat(
                label: 'Draft progress',
                value: !i.loaded ? '–' : (i.completion == null ? '—' : '${i.completion}%'),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _MiniStat extends StatelessWidget {
  const _MiniStat({required this.label, required this.value, this.alert = false});
  final String label;
  final String value;
  final bool alert;

  @override
  Widget build(BuildContext context) {
    const amber = Color(0xFFF5B66B);
    return Expanded(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              if (alert) ...[
                Container(width: 7, height: 7, decoration: const BoxDecoration(color: amber, shape: BoxShape.circle)),
                const SizedBox(width: 6),
              ],
              Text(value, style: mono(size: 18, color: alert ? amber : Colors.white)),
            ],
          ),
          const SizedBox(height: 2),
          Text(label, style: const TextStyle(fontSize: 11, color: Colors.white60)),
        ],
      ),
    );
  }
}

// ───────────────────────── Filter ─────────────────────────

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

// ───────────────────────── Report cards ─────────────────────────

/// Open draft: progress up top, one facts line, expiry, View / Continue.
class _DraftCard extends StatelessWidget {
  const _DraftCard({
    required this.report,
    required this.stuck,
    required this.online,
    required this.onView,
    required this.onContinue,
  });
  final CrashReportSummary report;
  final bool stuck;
  final bool online;
  final VoidCallback onView;
  final VoidCallback onContinue;

  @override
  Widget build(BuildContext context) {
    final r = report;
    final total = r.totalSections == 0 ? 7 : r.totalSections;
    final facts = [
      if (r.paperBookBarcode?.isNotEmpty == true) 'Book ${r.paperBookBarcode}',
      'Updated ${relativeTime(r.updatedAt).toLowerCase()}',
    ].join(' · ');

    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(22),
      shadowColor: CrColors.deep.withValues(alpha: 0.08),
      elevation: 3,
      child: InkWell(
        borderRadius: BorderRadius.circular(22),
        onTap: onContinue,
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  Container(
                    width: 42,
                    height: 42,
                    decoration: BoxDecoration(color: CrColors.amberSoft, borderRadius: BorderRadius.circular(13)),
                    child: const Icon(Icons.edit_note_rounded, color: CrColors.amberInk, size: 22),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(r.displayId, style: mono(size: 16, color: r.localOnly ? CrColors.muted : CrColors.ink)),
                        const SizedBox(height: 2),
                        if (r.pendingSync)
                          _SyncLine(stuck: stuck, online: online)
                        else
                          Text(facts,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                      ],
                    ),
                  ),
                  StatusPill(r.status),
                ],
              ),
              const SizedBox(height: 14),
              // A–G progress
              Row(
                children: [
                  for (var i = 0; i < total; i++) ...[
                    if (i > 0) const SizedBox(width: 4),
                    Expanded(
                      child: Column(
                        children: [
                          Container(
                            height: 6,
                            decoration: BoxDecoration(
                              color: i < r.savedSections ? CrColors.accent : const Color(0xFFE3E9DD),
                              borderRadius: BorderRadius.circular(3),
                            ),
                          ),
                          const SizedBox(height: 4),
                          Text(String.fromCharCode(65 + i),
                              style: TextStyle(
                                fontSize: 10,
                                fontWeight: FontWeight.w600,
                                color: i < r.savedSections ? CrColors.accent : CrColors.muted,
                              )),
                        ],
                      ),
                    ),
                  ],
                ],
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  if (r.expiresAt != null) ...[
                    Icon(Icons.timer_outlined, size: 15, color: r.isExpiringSoon ? CrColors.warning : CrColors.muted),
                    const SizedBox(width: 5),
                    Expanded(
                      child: Text(
                        expiresIn(r.expiresAt!),
                        style: TextStyle(
                          fontSize: 12,
                          fontWeight: FontWeight.w600,
                          color: r.isExpiringSoon ? CrColors.amberInk : CrColors.muted,
                        ),
                      ),
                    ),
                  ] else
                    const Spacer(),
                  TextButton(
                    style: TextButton.styleFrom(
                      foregroundColor: CrColors.label,
                      minimumSize: const Size(0, 38),
                      padding: const EdgeInsets.symmetric(horizontal: 14),
                      textStyle: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600),
                    ),
                    onPressed: onView,
                    child: const Text('View'),
                  ),
                  const SizedBox(width: 4),
                  FilledButton.icon(
                    style: FilledButton.styleFrom(
                      minimumSize: const Size(0, 38),
                      padding: const EdgeInsets.symmetric(horizontal: 16),
                      textStyle: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                    ),
                    onPressed: onContinue,
                    icon: const Icon(Icons.arrow_forward_rounded, size: 16),
                    iconAlignment: IconAlignment.end,
                    label: const Text('Continue'),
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

/// Submitted / expired / cancelled: two lines, whole card opens the report.
class _CompactCard extends StatelessWidget {
  const _CompactCard({required this.report, required this.stuck, required this.online, required this.onTap});
  final CrashReportSummary report;
  final bool stuck;
  final bool online;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final r = report;
    final (IconData icon, Color tint, Color soft) = switch (r.status) {
      ReportStatus.submitted => (Icons.task_alt_rounded, CrColors.accent, CrColors.accentSoft),
      ReportStatus.expired => (Icons.timer_off_outlined, CrColors.slate, const Color(0xFFEEF0F2)),
      _ => (Icons.block_rounded, CrColors.danger, const Color(0xFFFBEDEB)),
    };
    final when = r.status == ReportStatus.submitted ? 'Submitted' : 'Updated';
    final facts = [
      if (r.paperBookBarcode?.isNotEmpty == true) 'Book ${r.paperBookBarcode}',
      '$when ${relativeTime(r.updatedAt).toLowerCase()}',
    ].join(' · ');

    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(14, 12, 10, 12),
          child: Row(
            children: [
              Container(
                width: 40,
                height: 40,
                decoration: BoxDecoration(color: soft, borderRadius: BorderRadius.circular(12)),
                child: Icon(icon, color: tint, size: 20),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(r.displayId, style: mono(size: 15)),
                    const SizedBox(height: 2),
                    if (r.pendingSync)
                      _SyncLine(stuck: stuck, online: online)
                    else
                      Text(facts,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                  ],
                ),
              ),
              StatusPill(r.status),
              const Icon(Icons.chevron_right_rounded, color: CrColors.muted, size: 20),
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

// ───────────────────────── Floating bottom nav ─────────────────────────

/// Five equal slots with the + exactly centred.
class _FloatingNav extends StatelessWidget {
  const _FloatingNav({
    required this.queued,
    required this.stuck,
    required this.onSync,
    required this.onNew,
    required this.onSearch,
    required this.onMenu,
  });
  final int queued;
  final bool stuck;
  final VoidCallback onSync;
  final VoidCallback onNew;
  final VoidCallback onSearch;
  final VoidCallback onMenu;

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      top: false,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
        child: Container(
          height: 72,
          padding: const EdgeInsets.symmetric(horizontal: 6),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(26),
            border: Border.all(color: CrColors.divider),
            boxShadow: [
              BoxShadow(color: CrColors.deep.withValues(alpha: 0.14), blurRadius: 30, offset: const Offset(0, 12)),
            ],
          ),
          child: Row(
            children: [
              Expanded(child: _NavItem(icon: Icons.space_dashboard_rounded, label: 'Reports', active: true, onTap: () {})),
              Expanded(
                child: _NavItem(
                  icon: Icons.cloud_sync_outlined,
                  label: 'Sync',
                  badge: queued,
                  alert: stuck,
                  onTap: onSync,
                ),
              ),
              Expanded(
                child: Center(
                  child: Material(
                    color: CrColors.accent,
                    elevation: 6,
                    shadowColor: CrColors.accent.withValues(alpha: 0.5),
                    shape: const CircleBorder(),
                    child: InkWell(
                      customBorder: const CircleBorder(),
                      onTap: onNew,
                      child: const SizedBox(
                        width: 54,
                        height: 54,
                        child: Icon(Icons.add_rounded, color: Colors.white, size: 28, semanticLabel: 'New report'),
                      ),
                    ),
                  ),
                ),
              ),
              Expanded(child: _NavItem(icon: Icons.search_rounded, label: 'Search', onTap: onSearch)),
              Expanded(child: _NavItem(icon: Icons.grid_view_rounded, label: 'Menu', onTap: onMenu)),
            ],
          ),
        ),
      ),
    );
  }
}

class _NavItem extends StatelessWidget {
  const _NavItem({
    required this.icon,
    required this.label,
    required this.onTap,
    this.active = false,
    this.badge = 0,
    this.alert = false,
  });
  final IconData icon;
  final String label;
  final VoidCallback onTap;
  final bool active;
  final int badge;
  final bool alert;

  @override
  Widget build(BuildContext context) {
    final color = active ? CrColors.accent : CrColors.muted;
    return Semantics(
      button: true,
      selected: active,
      label: badge > 0 ? '$label, $badge waiting' : label,
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Stack(
              clipBehavior: Clip.none,
              children: [
                AnimatedContainer(
                  duration: const Duration(milliseconds: 200),
                  width: 52,
                  height: 30,
                  decoration: BoxDecoration(
                    color: active ? CrColors.accentSoft : Colors.transparent,
                    borderRadius: BorderRadius.circular(15),
                  ),
                  child: Icon(icon, color: color, size: 22),
                ),
                if (badge > 0)
                  Positioned(
                    right: 4,
                    top: -4,
                    child: Container(
                      constraints: const BoxConstraints(minWidth: 18),
                      height: 18,
                      padding: const EdgeInsets.symmetric(horizontal: 5),
                      decoration: BoxDecoration(
                        color: alert ? CrColors.warning : CrColors.accent,
                        borderRadius: BorderRadius.circular(9),
                        border: Border.all(color: Colors.white, width: 2),
                      ),
                      alignment: Alignment.center,
                      child: Text('$badge',
                          style: const TextStyle(color: Colors.white, fontSize: 9, fontWeight: FontWeight.w800)),
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 4),
            Text(label,
                style: TextStyle(
                  fontSize: 11,
                  color: active ? CrColors.accent : CrColors.label,
                  fontWeight: active ? FontWeight.w700 : FontWeight.w500,
                )),
          ],
        ),
      ),
    );
  }
}

class _StuckBanner extends StatelessWidget {
  const _StuckBanner({required this.count, required this.onTap});
  final int count;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: CrColors.amberSoft,
      borderRadius: BorderRadius.circular(16),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
          child: Row(
            children: [
              const Icon(Icons.cloud_off_rounded, color: CrColors.amberInk, size: 20),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  '$count ${count == 1 ? 'item' : 'items'} couldn\'t sync',
                  style: const TextStyle(color: CrColors.amberInk, fontWeight: FontWeight.w700),
                ),
              ),
              const Text('Review', style: TextStyle(color: CrColors.amberInk, fontWeight: FontWeight.w600)),
              const Icon(Icons.chevron_right_rounded, color: CrColors.amberInk),
            ],
          ),
        ),
      ),
    );
  }
}

class _SyncLine extends StatelessWidget {
  const _SyncLine({required this.stuck, required this.online});
  final bool stuck;
  final bool online;

  @override
  Widget build(BuildContext context) {
    final color = stuck ? CrColors.amberInk : CrColors.muted;
    final text = stuck ? 'Couldn\'t sync' : (online ? 'Syncing…' : 'Saved on phone · waiting for signal');
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(stuck ? Icons.cloud_off_rounded : Icons.cloud_upload_outlined, size: 13, color: color),
        const SizedBox(width: 4),
        Flexible(
          child: Text(text,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: TextStyle(fontSize: 12, color: color, fontWeight: FontWeight.w600)),
        ),
      ],
    );
  }
}
