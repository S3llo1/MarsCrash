import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/theme.dart';
import '../sync/sync_controller.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'form_kit.dart';
import 'person_draft.dart';
import 'person_editor.dart';

/// Section C (drivers & passengers) or Section E (pedestrians & bicyclists).
/// A list of people; each opens a full-screen editor. Saves the whole group at once.
class SectionPersons extends ConsumerStatefulWidget {
  const SectionPersons({
    super.key,
    required this.report,
    required this.readOnly,
    required this.onSaved,
    required this.pedestrians,
  });
  final ReportDetail report;
  final bool readOnly;
  final VoidCallback onSaved;
  final bool pedestrians; // false = Section C, true = Section E

  @override
  ConsumerState<SectionPersons> createState() => _SectionPersonsState();
}

class _SectionPersonsState extends ConsumerState<SectionPersons> {
  late final List<PersonDraft> _people;
  late final List<String> _vehicleLetters;
  bool _saving = false;

  String get _letter => widget.pedestrians ? 'E' : 'C';

  @override
  void initState() {
    super.initState();
    final vehicles = widget.report.list('vehicles');
    final byId = {for (final v in vehicles) s(v['id']): s(v['vehicleLetter'])};
    _vehicleLetters = {for (final v in vehicles) s(v['vehicleLetter']).toUpperCase()}.where((l) => l.isNotEmpty).toList()..sort();
    if (_vehicleLetters.isEmpty) _vehicleLetters.add('A');

    _people = [
      for (final p in widget.report.list('persons'))
        if (PersonKind.parse(p['role']).isPedestrianSide == widget.pedestrians) PersonDraft.fromJson(p, byId),
    ];
  }

  Iterable<PersonDraft> _of(PersonKind k) => _people.where((p) => p.kind == k);

  Future<void> _open(PersonDraft p) async {
    await Navigator.of(context).push(MaterialPageRoute<bool>(
      builder: (_) => PersonEditor(
        person: p,
        vehicleLetters: _vehicleLetters,
        editable: widget.report.isEditable && !widget.readOnly,
      ),
    ));
    setState(() {}); // refresh tiles with the edits
  }

  Future<void> _add(PersonKind kind) async {
    final String code;
    var vehicle = _vehicleLetters.first;
    switch (kind) {
      case PersonKind.driver:
        // Next vehicle without a driver gets the next driver.
        final taken = _of(PersonKind.driver).map((d) => d.vehicleLetter).toSet();
        vehicle = _vehicleLetters.firstWhere((l) => !taken.contains(l), orElse: () => _vehicleLetters.first);
        code = vehicle;
      case PersonKind.passenger:
        code = '${_of(PersonKind.passenger).length + 1}';
      case PersonKind.pedestrian:
      case PersonKind.bicyclist:
        code = String.fromCharCode('P'.codeUnitAt(0) + _people.length);
    }
    final p = PersonDraft(kind: kind, partyCode: code, vehicleLetter: vehicle);
    setState(() => _people.add(p));
    await _open(p);
  }

  Future<void> _remove(PersonDraft p) async {
    final yes = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text('Remove ${p.kind.apiName.toLowerCase()} ${p.partyCode}?'),
        content: Text(p.displayName == 'No name yet'
            ? 'Everything captured for this person will be removed from the report.'
            : '${p.displayName} and everything captured for them will be removed from the report.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Keep')),
          TextButton(
            style: TextButton.styleFrom(foregroundColor: CrColors.danger),
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Remove'),
          ),
        ],
      ),
    );
    if (yes == true) setState(() => _people.remove(p));
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      await ref.read(captureRepositoryProvider).queueSection(
            ref.read(syncProvider.notifier),
            widget.report.id,
            _letter,
            widget.pedestrians ? 'Pedestrians' : 'Drivers & passengers',
            {'persons': [for (final p in _people) p.toRequest()]},
          );
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Section $_letter saved')));
      widget.onSaved();
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Widget _group(String title, List<PersonKind> kinds, String addLabel, PersonKind addKind, bool editable, String empty) {
    final list = _people.where((p) => kinds.contains(p.kind)).toList();
    return FormCard(
      title: title,
      trailing: editable
          ? TextButton.icon(
              onPressed: () => _add(addKind),
              icon: const Icon(Icons.person_add_alt_1_rounded, size: 18),
              label: Text(addLabel),
            )
          : null,
      children: [
        if (list.isEmpty) Text(empty, style: const TextStyle(color: CrColors.muted)),
        for (final p in list)
          PersonTile(
            key: ObjectKey(p),
            person: p,
            editable: editable,
            onTap: () => _open(p),
            onRemove: () => _remove(p),
          ),
      ],
    );
  }

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable && !widget.readOnly;

    return SectionScaffold(
      letter: _letter,
      title: widget.pedestrians ? 'Pedestrians & bicyclists' : 'Drivers & passengers',
      editable: editable,
      saving: _saving,
      onSave: _save,
      saveLabel: widget.pedestrians ? 'Save & continue to F' : 'Save & continue to D',
      children: widget.pedestrians
          ? [
              _group('Pedestrians & bicyclists', const [PersonKind.pedestrian, PersonKind.bicyclist], 'Add', PersonKind.pedestrian,
                  editable, 'No pedestrians or bicyclists. Leave empty if none were involved.'),
            ]
          : [
              _group('Drivers', const [PersonKind.driver], 'Add driver', PersonKind.driver, editable, 'Add the driver of each vehicle.'),
              _group('Passengers', const [PersonKind.passenger], 'Add passenger', PersonKind.passenger, editable,
                  'No passengers recorded.'),
            ],
    );
  }
}
