import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../attachments/attachments_screen.dart';
import '../scan/disc_info.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'section_a_location.dart';
import 'section_b_vehicles.dart';
import 'section_d_environment.dart';
import 'section_f_factors.dart';
import 'section_g_official.dart';
import 'section_persons.dart';

const _sections = ['A', 'B', 'C', 'D', 'E', 'F', 'G'];
const _sectionTitles = {
  'A': 'Location',
  'B': 'Vehicles',
  'C': 'Drivers & passengers',
  'D': 'Environment',
  'E': 'Pedestrians',
  'F': 'Factors & witnesses',
  'G': 'Official use',
};

class CaptureScreen extends ConsumerStatefulWidget {
  const CaptureScreen({super.key, required this.reportId, this.initialDisc, this.readOnly = false});
  final String reportId;
  final DiscInfo? initialDisc;
  final bool readOnly; // opened via View

  @override
  ConsumerState<CaptureScreen> createState() => _CaptureScreenState();
}

class _CaptureScreenState extends ConsumerState<CaptureScreen> {
  String? _section; // opens on the first unsaved section

  @override
  Widget build(BuildContext context) {
    final detail = ref.watch(reportDetailProvider(widget.reportId));

    return detail.when(
      loading: () => const Scaffold(body: Center(child: CircularProgressIndicator())),
      error: (e, _) => Scaffold(
        appBar: AppBar(),
        body: Center(
          child: Padding(
            padding: const EdgeInsets.all(32),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(e.toString(), textAlign: TextAlign.center),
                const SizedBox(height: 12),
                FilledButton.tonal(
                  onPressed: () => ref.invalidate(reportDetailProvider(widget.reportId)),
                  child: const Text('Try again'),
                ),
              ],
            ),
          ),
        ),
      ),
      data: (report) => _buildLoaded(report),
    );
  }

  Widget _body(ReportDetail report) {
    final id = report.id;
    final section = _section!;
    void next(String s) => setState(() => _section = s);
    return switch (section) {
      'A' => SectionALocation(key: ValueKey('$id-A'), report: report, readOnly: widget.readOnly, onSaved: () => next('B')),
      'B' => SectionBVehicles(
          key: ValueKey('$id-B'),
          report: report,
          readOnly: widget.readOnly,
          initialDisc: widget.initialDisc,
          onSaved: () => next('C'),
        ),
      'C' => SectionPersons(key: ValueKey('$id-C'), report: report, readOnly: widget.readOnly, pedestrians: false, onSaved: () => next('D')),
      'E' => SectionPersons(key: ValueKey('$id-E'), report: report, readOnly: widget.readOnly, pedestrians: true, onSaved: () => next('F')),
      'D' => SectionDEnvironment(key: ValueKey('$id-D'), report: report, readOnly: widget.readOnly, onSaved: () => next('E')),
      'F' => SectionFFactors(key: ValueKey('$id-F'), report: report, readOnly: widget.readOnly, onSaved: () => next('G')),
      'G' => SectionGOfficial(key: ValueKey('$id-G'), report: report, readOnly: widget.readOnly, onSubmitted: () => context.pop()),
      _ => _ComingNext(section: section),
    };
  }

  Widget _buildLoaded(ReportDetail report) {
    _section ??= widget.initialDisc != null
        ? 'B'
        : _sections.firstWhere((x) => !report.savedSections.contains(x), orElse: () => 'A');
    return Scaffold(
        backgroundColor: CrColors.surface,
        body: Column(
          children: [
            _TopBar(
              report: report,
              readOnly: widget.readOnly || !report.isEditable,
              current: _section!,
              onSection: (s) => setState(() => _section = s),
            ),
            Expanded(
              child: _body(report),
            ),
          ],
        ),
    );
  }
}

class _TopBar extends StatelessWidget {
  const _TopBar({required this.report, required this.readOnly, required this.current, required this.onSection});
  final ReportDetail report;
  final bool readOnly;
  final String current;
  final ValueChanged<String> onSection;

  @override
  Widget build(BuildContext context) {
    return Container(
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(bottom: BorderSide(color: CrColors.divider)),
      ),
      child: SafeArea(
        bottom: false,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 8, 16, 14),
          child: Column(
            children: [
              Row(
                children: [
                  IconButton.filledTonal(
                    tooltip: 'Close',
                    style: IconButton.styleFrom(backgroundColor: CrColors.field, foregroundColor: CrColors.ink),
                    onPressed: () => context.pop(),
                    icon: const Icon(Icons.close_rounded, size: 20),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(report.displayId, style: mono(size: 17, color: report.marsId.isEmpty ? CrColors.muted : CrColors.ink)),
                        const SizedBox(height: 1),
                        Text(
                          '${report.savedSections.length} of 7 sections saved${readOnly ? ' · view only' : ''}',
                          style: const TextStyle(fontSize: 12, color: CrColors.muted, fontWeight: FontWeight.w500),
                        ),
                      ],
                    ),
                  ),
                  EvidenceButton(
                    count: evidenceCount(report),
                    onTap: () => context.push('/reports/${report.id}/attachments'),
                  ),
                ],
              ),
              const SizedBox(height: 14),
              Row(
                children: [
                  for (final s in _sections) ...[
                    if (s != 'A') const SizedBox(width: 6),
                    Expanded(
                      child: _SectionTab(
                        letter: s,
                        saved: report.savedSections.contains(s),
                        current: s == current,
                        onTap: () => onSection(s),
                      ),
                    ),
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

class _SectionTab extends StatelessWidget {
  const _SectionTab({required this.letter, required this.saved, required this.current, required this.onTap});
  final String letter;
  final bool saved;
  final bool current;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final bg = current ? Colors.white : (saved ? CrColors.accent : CrColors.field);
    final fg = current ? CrColors.accent : (saved ? Colors.white : CrColors.muted);
    return Semantics(
      button: true,
      selected: current,
      label: 'Section $letter${saved ? ', saved' : ''}',
      child: Material(
        color: bg,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(10),
          side: current ? const BorderSide(color: CrColors.accent, width: 2) : BorderSide.none,
        ),
        child: InkWell(
          borderRadius: BorderRadius.circular(10),
          onTap: onTap,
          child: SizedBox(
            height: 36,
            child: Center(
              child: Text(letter, style: TextStyle(fontSize: 13, fontWeight: FontWeight.w700, color: fg)),
            ),
          ),
        ),
      ),
    );
  }
}

class _ComingNext extends StatelessWidget {
  const _ComingNext({required this.section});
  final String section;

  @override
  Widget build(BuildContext context) {
    return ListView(
      padding: const EdgeInsets.all(20),
      children: [
        Text('SECTION $section',
            style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w700, letterSpacing: 1, color: CrColors.muted)),
        Text(_sectionTitles[section] ?? '', style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w700)),
        const SizedBox(height: 16),
        Container(
          padding: const EdgeInsets.all(20),
          decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(20)),
          child: const Column(
            children: [
              Icon(Icons.construction_rounded, color: CrColors.accent, size: 32),
              SizedBox(height: 10),
              Text('Not on mobile yet', style: TextStyle(fontSize: 16, fontWeight: FontWeight.w700)),
              SizedBox(height: 6),
              Text(
                'Complete this section on the web for now. It comes to the app next.',
                textAlign: TextAlign.center,
                style: TextStyle(color: CrColors.muted),
              ),
            ],
          ),
        ),
      ],
    );
  }
}
