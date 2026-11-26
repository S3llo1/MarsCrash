import 'dart:io';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:signature/signature.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import '../../core/local_store.dart';
import '../../core/theme.dart';
import '../attachments/attachments_repository.dart';
import '../auth/auth_controller.dart';
import '../sync/sync_controller.dart';
import '../sync/sync_models.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'form_kit.dart';

/// Signature categories; must match the API's AttachmentCategory names.
const inspectedSignatureCategory = 'InspectedBySignature';
const completedSignatureCategory = 'CompletedBySignature';

const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

/// Section G · for official use (CR1 page 4), then Submit. Officials only, like the web; everyone else sees
/// the block locked and can still submit their report for verification.
class SectionGOfficial extends ConsumerStatefulWidget {
  const SectionGOfficial({super.key, required this.report, required this.readOnly, required this.onSubmitted});
  final ReportDetail report;
  final bool readOnly;
  final VoidCallback onSubmitted;

  @override
  ConsumerState<SectionGOfficial> createState() => _SectionGOfficialState();
}

class _SectionGOfficialState extends ConsumerState<SectionGOfficial> {
  late final Map<String, String> f;
  DateTime? _dateStamp;
  DateTime? _completedAt;
  bool _saving = false;

  static const _textKeys = [
    'occurredObNumber', 'occurredAccidentRegisterNo', 'occurredSapsCasNo', 'occurredDepartmentName',
    'inspectedByInitials', 'inspectedByRank', 'inspectedBySurname', 'inspectedByServiceNumber', 'inspectedComments',
    'reportedDepartmentName', 'reportedObNumber',
    'completedByRole', 'completedByInitials', 'completedByRank', 'completedBySurname', 'completedByServiceNumber',
  ];

  @override
  void initState() {
    super.initState();
    final rev = widget.report.map('officialReview');
    final loc = widget.report.map('location');
    f = {for (final k in _textKeys) k: s(rev[k])};
    if (f['occurredSapsCasNo']!.isEmpty) f['occurredSapsCasNo'] = s(loc['casNumber']);
    f['capturingNumber'] = s(loc['capturingNumber']);
    _dateStamp = _sast(rev['officialDateStampUtc'] ?? rev['dateStamp']);
    _completedAt = _sast(rev['completedAtUtc']);
  }

  /// API timestamps are UTC; the form shows South African time (UTC+2), as captured.
  static DateTime? _sast(Object? v) {
    final d = DateTime.tryParse(s(v));
    return d?.toUtc().add(const Duration(hours: 2));
  }

  bool get _isOfficial => ref.read(authProvider).user?.isOfficer ?? false;

  Future<void> _pickDateStamp() async {
    final d = await showDatePicker(
      context: context,
      initialDate: _dateStamp ?? DateTime.now(),
      firstDate: DateTime(2000),
      lastDate: DateTime.now(),
    );
    if (d != null) setState(() => _dateStamp = d);
  }

  Future<void> _pickCompleted() async {
    final base = _completedAt ?? DateTime.now();
    final d = await showDatePicker(context: context, initialDate: base, firstDate: DateTime(2000), lastDate: DateTime.now());
    if (d == null || !mounted) return;
    final t = await showTimePicker(context: context, initialTime: TimeOfDay.fromDateTime(base));
    if (t == null) return;
    setState(() => _completedAt = DateTime(d.year, d.month, d.day, t.hour, t.minute));
  }

  static String _two(int n) => n.toString().padLeft(2, '0');
  static String _isoDate(DateTime d) => '${d.year}-${_two(d.month)}-${_two(d.day)}';
  static String _show(DateTime d) => '${d.day} ${_months[d.month - 1]} ${d.year}';

  Future<void> _save() async {
    setState(() => _saving = true);
    final body = <String, dynamic>{
      for (final k in _textKeys) k: k == 'inspectedComments' ? orNull(f[k]!) : orNull(f[k]!),
      'capturingNumber': orNull(f['capturingNumber']!),
      'dateStamp': _dateStamp == null ? null : _isoDate(_dateStamp!),
      'completedDate': _completedAt == null ? null : _isoDate(_completedAt!),
      'completedTime': _completedAt == null ? null : '${_two(_completedAt!.hour)}:${_two(_completedAt!.minute)}:00',
    };
    try {
      await ref
          .read(captureRepositoryProvider)
          .queueSection(ref.read(syncProvider.notifier), widget.report.id, 'G', 'Official use', body);
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Section G saved')));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Widget _field(String key, String label, {String? hint, int maxLines = 1, bool upper = true}) => LabeledField(
        fieldKey: key,
        label: label,
        hint: hint,
        maxLines: maxLines,
        upper: upper,
        value: f[key]!,
        onChanged: (v) => f[key] = v,
      );

  @override
  Widget build(BuildContext context) {
    final official = _isOfficial;
    // Officials may complete page 4 even after submission (the API allows it), citizens never.
    final editable = official && !widget.readOnly && widget.report.status != 'Cancelled';

    return SectionScaffold(
      letter: 'G',
      title: 'Official use',
      editable: editable,
      saving: _saving,
      onSave: _save,
      saveLabel: 'Save official use',
      children: [
        if (!official)
          const _LockedNotice()
        else ...[
          FormCard(title: 'Office where the crash occurred', children: [
            FieldRow(left: _field('occurredObNumber', 'OB number'), right: _field('occurredAccidentRegisterNo', 'Accident register no.')),
            _field('occurredSapsCasNo', 'SAPS CAS no.', hint: '0412/11/2026'),
            _field('occurredDepartmentName', 'Department (Met / Mun Pol / Traffic / SAPS)'),
            PickerField(
              label: 'Date stamp',
              text: _dateStamp == null ? 'Choose date' : _show(_dateStamp!),
              icon: Icons.event_available_outlined,
              onTap: editable ? _pickDateStamp : () {},
            ),
          ]),
          FormCard(title: 'Inspected by', children: [
            FieldRow(left: _field('inspectedByInitials', 'Initials'), right: _field('inspectedByRank', 'Rank')),
            _field('inspectedBySurname', 'Surname'),
            FieldRow(left: _field('inspectedByServiceNumber', 'Service number'), right: _field('capturingNumber', 'Capturing number')),
            _field('inspectedComments', 'Comments', maxLines: 3, upper: false),
            SignaturePadCard(
              report: widget.report,
              category: inspectedSignatureCategory,
              title: 'Inspecting official’s signature',
              editable: editable,
            ),
          ]),
          FormCard(title: 'Office where reported / completed', children: [
            _field('reportedDepartmentName', 'Department (Met / Mun Pol / Traffic / SAPS)'),
            _field('reportedObNumber', 'OB number'),
          ]),
          FormCard(title: 'Completed by', children: [
            _field('completedByRole', 'Role', hint: 'Driver, official, etc.'),
            FieldRow(left: _field('completedByInitials', 'Initials'), right: _field('completedByRank', 'Rank')),
            _field('completedBySurname', 'Surname'),
            _field('completedByServiceNumber', 'Service number'),
            PickerField(
              label: 'Date & time completed',
              text: _completedAt == null
                  ? 'Choose date and time'
                  : '${_show(_completedAt!)} · ${_two(_completedAt!.hour)}:${_two(_completedAt!.minute)}',
              icon: Icons.schedule_rounded,
              onTap: editable ? _pickCompleted : () {},
            ),
            SignaturePadCard(
              report: widget.report,
              category: completedSignatureCategory,
              title: 'Completing official’s signature',
              editable: editable,
            ),
          ]),
        ],
        SubmitCard(report: widget.report, readOnly: widget.readOnly, onSubmitted: widget.onSubmitted),
      ],
    );
  }
}

class _LockedNotice extends StatelessWidget {
  const _LockedNotice();

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.all(16),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(16),
          border: Border.all(color: CrColors.stroke),
        ),
        child: const Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(Icons.lock_outline_rounded, color: CrColors.muted),
            SizedBox(width: 12),
            Expanded(
              child: Text(
                'This block is completed by authorised SAPS / MMT officials after station verification '
                '(CR1 Rules 21 & 27). You can still submit your report below.',
                style: TextStyle(color: CrColors.label, height: 1.4),
              ),
            ),
          ],
        ),
      );
}

// ───────────── Signatures ─────────────

/// One CR1 page 4 signature: shows the saved one (queued copy first, else the server's latest) and,
/// when editable, a pad to sign. A new signature replaces the old one on the form; it uploads through the outbox.
class SignaturePadCard extends ConsumerStatefulWidget {
  const SignaturePadCard({super.key, required this.report, required this.category, required this.title, required this.editable});
  final ReportDetail report;
  final String category;
  final String title;
  final bool editable;

  @override
  ConsumerState<SignaturePadCard> createState() => _SignaturePadCardState();
}

class _SignaturePadCardState extends ConsumerState<SignaturePadCard> {
  late final SignatureController _pad = SignatureController(
    penStrokeWidth: 2.6,
    penColor: const Color(0xFF0B2A6F), // ballpoint blue, as on the PDF
    exportBackgroundColor: Colors.transparent,
  );
  bool _signing = false;
  bool _saving = false;

  @override
  void dispose() {
    _pad.dispose();
    super.dispose();
  }

  Future<void> _saveSignature() async {
    if (_pad.isEmpty) return;
    setState(() => _saving = true);
    try {
      final png = await _pad.toPngBytes(height: 300, width: 900);
      if (png == null) return;
      final store = ref.read(localStoreProvider);
      final jobId = newGuid();
      final path = '${store.filesDir.path}/$jobId.png';
      await File(path).writeAsBytes(png, flush: true);
      await ref.read(syncProvider.notifier).enqueue(SyncJob(
            id: jobId,
            kind: JobKind.uploadAttachment,
            reportId: widget.report.id,
            createdAt: DateTime.now(),
            payload: {
              'filePath': path,
              'fileName': '${widget.category == inspectedSignatureCategory ? 'inspected-by' : 'completed-by'}-signature.png',
              'category': widget.category,
              'label': widget.title,
            },
          ));
      _pad.clear();
      if (mounted) setState(() => _signing = false);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final queued = ref
        .watch(syncProvider)
        .jobs
        .where((j) => j.reportId == widget.report.id && j.payload['category'] == widget.category)
        .lastOrNull;
    final server = widget.report.attachments.where((a) => a.category == widget.category).lastOrNull;

    Widget? saved;
    if (queued != null) {
      saved = Image.file(File(queued.payload['filePath'] as String), fit: BoxFit.contain);
    } else if (server != null) {
      saved = ref.watch(attachmentBytesProvider((reportId: widget.report.id, attachmentId: server.id))).when(
            data: (b) => Image.memory(b, fit: BoxFit.contain),
            loading: () => const Center(child: CircularProgressIndicator(strokeWidth: 2)),
            error: (_, _) => const Center(child: Icon(Icons.broken_image_outlined, color: CrColors.muted)),
          );
    }

    final box = BoxDecoration(
      color: Colors.white,
      borderRadius: BorderRadius.circular(12),
      border: Border.all(color: _signing ? CrColors.accent : CrColors.boxBorder, width: _signing ? 2 : 1),
    );

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(children: [
          Expanded(child: Text(widget.title, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label))),
          if (queued != null)
            const Text('Waiting to upload', style: TextStyle(fontSize: 12, color: CrColors.amberInk, fontWeight: FontWeight.w600))
          else if (server != null)
            const Text('Signed', style: TextStyle(fontSize: 12, color: CrColors.accent, fontWeight: FontWeight.w700)),
        ]),
        const SizedBox(height: 8),
        AspectRatio(
          aspectRatio: 3,
          child: DecoratedBox(
            decoration: box,
            child: ClipRRect(
              borderRadius: BorderRadius.circular(11),
              child: _signing
                  ? Stack(children: [
                      Signature(controller: _pad, backgroundColor: Colors.white),
                      const Positioned(
                        left: 12,
                        right: 12,
                        bottom: 18,
                        child: IgnorePointer(child: Divider(color: CrColors.stroke, thickness: 1)),
                      ),
                      const Positioned(
                        left: 12,
                        bottom: 4,
                        child: IgnorePointer(child: Text('Sign above the line', style: TextStyle(fontSize: 11, color: CrColors.muted))),
                      ),
                    ])
                  : saved ??
                      const Center(
                        child: Text('Not signed yet', style: TextStyle(color: CrColors.muted, fontWeight: FontWeight.w600)),
                      ),
            ),
          ),
        ),
        if (widget.editable) ...[
          const SizedBox(height: 8),
          if (_signing)
            Row(children: [
              TextButton(onPressed: _saving ? null : () => setState(() { _pad.clear(); _signing = false; }), child: const Text('Cancel')),
              const Spacer(),
              TextButton.icon(onPressed: _saving ? null : _pad.clear, icon: const Icon(Icons.restart_alt_rounded), label: const Text('Clear')),
              const SizedBox(width: 6),
              FilledButton.icon(
                onPressed: _saving ? null : _saveSignature,
                icon: _saving
                    ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                    : const Icon(Icons.check_rounded),
                label: const Text('Use signature'),
              ),
            ])
          else
            OutlinedButton.icon(
              onPressed: () => setState(() => _signing = true),
              icon: const Icon(Icons.draw_outlined),
              label: Text(saved == null ? 'Sign' : 'Sign again'),
            ),
        ],
      ],
    );
  }
}

// ───────────── Submit ─────────────

/// Submits the report (CR1 Rules 10 & 11). Queued changes upload first; the server then checks the required
/// sections and locks the report. Submitting needs a connection.
class SubmitCard extends ConsumerStatefulWidget {
  const SubmitCard({super.key, required this.report, required this.readOnly, required this.onSubmitted});
  final ReportDetail report;
  final bool readOnly;
  final VoidCallback onSubmitted;

  @override
  ConsumerState<SubmitCard> createState() => _SubmitCardState();
}

class _SubmitCardState extends ConsumerState<SubmitCard> {
  bool _submitting = false;
  List<String> _missing = const [];
  String? _error;

  /// Rule 10: A–D always; Rule 11: F when someone was hurt, a pedestrian was involved or dangerous goods were carried.
  List<String> _localMissing() {
    final saved = widget.report.savedSections;
    return [
      for (final (letter, name) in const [('A', 'Location'), ('B', 'Vehicles'), ('C', 'Drivers'), ('D', 'Environment')])
        if (!saved.contains(letter)) 'Section $letter ($name)',
    ];
  }

  Future<void> _submit() async {
    final sure = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Submit this CR1?'),
        content: const Text(
          'The report is checked against CR1 Rules 10 & 11 and then locked. No further changes can be made after submission.',
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Not yet')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Submit report')),
        ],
      ),
    );
    if (sure != true || !mounted) return;

    setState(() {
      _submitting = true;
      _error = null;
      _missing = const [];
    });
    try {
      // Everything captured on the phone must reach the server first.
      final sync = ref.read(syncProvider.notifier);
      await sync.syncNow();
      final waiting = ref.read(syncProvider).jobs.where((j) => j.reportId == widget.report.id).length;
      if (waiting > 0) {
        setState(() => _error = waiting == 1
            ? '1 change is still waiting to upload. Connect to the internet (or fix it on the Sync screen) and try again.'
            : '$waiting changes are still waiting to upload. Connect to the internet (or fix them on the Sync screen) and try again.');
        return;
      }

      await ref.read(dioProvider).post('/api/crash-reports/${widget.report.id}/submit');
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Report submitted')));
      widget.onSubmitted();
    } catch (e) {
      final err = ApiException.from(e);
      final missing = err.fieldErrors['MissingSections'];
      setState(() {
        if (missing != null && missing.isNotEmpty) {
          _missing = missing;
        } else {
          _error = err.message;
        }
      });
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final report = widget.report;
    final submitted = !report.isEditable;
    final missing = _missing.isNotEmpty ? _missing : _localMissing();

    return FormCard(
      title: 'Submit report',
      children: [
        if (submitted)
          _Banner(
            icon: Icons.verified_outlined,
            color: CrColors.accent,
            background: CrColors.accentSoft,
            text: 'This report is ${report.status.toLowerCase()}. It can no longer be changed.',
          )
        else ...[
          if (missing.isNotEmpty)
            _Banner(
              icon: Icons.checklist_rounded,
              color: CrColors.amberInk,
              background: CrColors.amberSoft,
              text: 'Still needed before submitting:\n• ${missing.join('\n• ')}',
            )
          else
            const _Banner(
              icon: Icons.task_alt_rounded,
              color: CrColors.accent,
              background: CrColors.accentSoft,
              text: 'Sections A–D are saved. The server also checks CR1 Rule 11 (Section F) when you submit.',
            ),
          if (_error != null) _Banner(icon: Icons.error_outline_rounded, color: CrColors.danger, background: const Color(0xFFFBECEB), text: _error!),
          if (!widget.readOnly)
            FilledButton.icon(
              style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(52)),
              onPressed: _submitting || _localMissing().isNotEmpty ? null : _submit,
              icon: _submitting
                  ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                  : const Icon(Icons.send_rounded),
              label: Text(_submitting ? 'Submitting…' : 'Submit CR1 report'),
            ),
        ],
      ],
    );
  }
}

class _Banner extends StatelessWidget {
  const _Banner({required this.icon, required this.color, required this.background, required this.text});
  final IconData icon;
  final Color color;
  final Color background;
  final String text;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(color: background, borderRadius: BorderRadius.circular(12)),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(icon, color: color, size: 20),
            const SizedBox(width: 10),
            Expanded(child: Text(text, style: TextStyle(color: color, height: 1.4, fontWeight: FontWeight.w500))),
          ],
        ),
      );
}
