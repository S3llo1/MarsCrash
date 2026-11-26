import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/theme.dart';
import '../sync/sync_controller.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'form_kit.dart';

class _Factor {
  const _Factor(this.category, this.code, this.label);
  final String category; // Human | Vehicle | RoadEnvironmental
  final String code;
  final String label;
}

const _otherCodes = {'Human': 'HUMAN_OTHER', 'Vehicle': 'VEHICLE_OTHER', 'RoadEnvironmental': 'ROAD_OTHER'};

// CR1 page 4 lists in printed order, codes identical to the web.
const _human = [
  _Factor('Human', 'CELL_PHONE_USAGE', 'Cell phone holding / usage'),
  _Factor('Human', 'DISREGARD_RED_TRAFFIC_LIGHT', 'Disregard for red traffic lights'),
  _Factor('Human', 'DISREGARD_STOP_SIGN', 'Disregard for stop sign'),
  _Factor('Human', 'DISREGARD_YIELD_SIGN', 'Disregard for yield sign'),
  _Factor('Human', 'FATIGUE_SLEEP', 'Fatigue: driver falling asleep'),
  _Factor('Human', 'FOLLOWED_TOO_CLOSELY', 'Followed vehicle too closely'),
  _Factor('Human', 'HIT_AND_RUN', 'Hit and run'),
  _Factor('Human', 'JAY_WALKING', 'Jay-walking pedestrian'),
  _Factor('Human', 'OVERTOOK_ONCOMING', 'Overtook in face of oncoming traffic'),
  _Factor('Human', 'OVERTOOK_BARRIER_LINE', 'Overtook across barrier line'),
  _Factor('Human', 'SPEED_TOO_HIGH', 'Speed too high for circumstances'),
  _Factor('Human', 'TURNED_IN_FRONT', 'Turned in front of oncoming traffic'),
  _Factor('Human', 'U_TURN', 'U-turn'),
  _Factor('Human', 'HUMAN_OTHER', 'Other'),
];
const _vehicle = [
  _Factor('Vehicle', 'BICYCLE_NO_REAR_REFLECTORS', 'Bicycle no rear reflectors'),
  _Factor('Vehicle', 'BICYCLE_NO_HEAD_LAMP', 'Bicycle no head lamp'),
  _Factor('Vehicle', 'BRAKES_FAULTY', 'Brakes faulty'),
  _Factor('Vehicle', 'BRAKE_LIGHTS_DIRTY', 'Brakes: lights dirty'),
  _Factor('Vehicle', 'CHEVRONS_DIRTY', 'Chevrons: dirty'),
  _Factor('Vehicle', 'CHEVRONS_NO_REFLECTIVE', 'Chevrons: no reflective stripes'),
  _Factor('Vehicle', 'HEADLIGHTS_BLINDING', 'Headlights blinding'),
  _Factor('Vehicle', 'HEADLIGHTS_FAULTY', 'Headlights faulty'),
  _Factor('Vehicle', 'HEADLIGHTS_NOT_ON', 'Headlights not switched on'),
  _Factor('Vehicle', 'OVERLOAD_CARGO', 'Overload: cargo'),
  _Factor('Vehicle', 'OVERLOAD_PASSENGERS', 'Overload: passengers'),
  _Factor('Vehicle', 'STEERING_FAULTY', 'Steering: faulty'),
  _Factor('Vehicle', 'TYRES_BURST', 'Tyres: burst prior to accident'),
  _Factor('Vehicle', 'TYRES_SMOOTH', 'Tyres: smooth'),
  _Factor('Vehicle', 'VEHICLE_OTHER', 'Other'),
];
const _road = [
  _Factor('RoadEnvironmental', 'ANIMALS_STRAY', 'Animals: stray / wild'),
  _Factor('RoadEnvironmental', 'BLIND_CORNER', 'Blind corner'),
  _Factor('RoadEnvironmental', 'BLIND_RISE', 'Blind rise'),
  _Factor('RoadEnvironmental', 'LIGHTING_POOR', 'Lighting: poor'),
  _Factor('RoadEnvironmental', 'ROAD_MARKINGS_POOR', 'Road markings poor / inadequate / none'),
  _Factor('RoadEnvironmental', 'TRAFFIC_LANE_NARROW', 'Road traffic lane narrow'),
  _Factor('RoadEnvironmental', 'ROAD_SIGNS_POOR', 'Road signs poor / inadequate / none'),
  _Factor('RoadEnvironmental', 'ROAD_SURFACE_POOR', 'Road surface poor'),
  _Factor('RoadEnvironmental', 'ROAD_SURFACE_WET', 'Road surface wet / slippery'),
  _Factor('RoadEnvironmental', 'ROAD_WORKS', 'Road works'),
  _Factor('RoadEnvironmental', 'SHARP_BEND', 'Sharp bend'),
  _Factor('RoadEnvironmental', 'TRAFFIC_LIGHTS_DEFECTIVE', 'Traffic lights defective'),
  _Factor('RoadEnvironmental', 'VISIBILITY_POOR', 'Visibility poor'),
  _Factor('RoadEnvironmental', 'VISIBILITY_SMOKE_FOG_RAIN', 'Visibility smoke / fog / rain / etc.'),
  _Factor('RoadEnvironmental', 'ROAD_OTHER', 'Other'),
];
const _all = [..._human, ..._vehicle, ..._road];
const _idTypes = [CodeOption('SA ID', 'SA ID'), CodeOption('Passport', 'Passport'), CodeOption('Other', 'Other')];
const _phoneTypes = [CodeOption('H', 'Home'), CodeOption('W', 'Work')];

class _Witness {
  _Witness(Map<String, dynamic> j)
      : surnameAndInitials = s(j['surnameAndInitials']),
        idType = j['idType'] == null ? 'SA ID' : s(j['idType']),
        idNumber = s(j['idNumber']),
        address = s(j['workOrContactAddress']),
        postalCode = s(j['postalCode']),
        cell = s(j['cellOrOtherPhone']),
        otherPhone = s(j['otherPhone']),
        otherPhoneType = s(j['otherPhoneType']);

  final key = UniqueKey();
  String surnameAndInitials, idType, idNumber, address, postalCode, cell, otherPhone, otherPhoneType;

  Map<String, dynamic> toRequest() => {
        'surnameAndInitials': surnameAndInitials.trim(),
        'idType': idType.isEmpty ? 'SA ID' : idType,
        'idNumber': orNull(idNumber),
        'workOrContactAddress': orNull(address),
        'postalCode': orNull(postalCode),
        'cellOrOtherPhone': orNull(cell),
        'otherPhone': orNull(otherPhone),
        'otherPhoneType': orNull(otherPhoneType),
      };
}

/// Section F · contributory factors (one major) and witnesses (CR1 page 4).
class SectionFFactors extends ConsumerStatefulWidget {
  const SectionFFactors({super.key, required this.report, required this.readOnly, required this.onSaved});
  final ReportDetail report;
  final bool readOnly;
  final VoidCallback onSaved;

  @override
  ConsumerState<SectionFFactors> createState() => _SectionFFactorsState();
}

class _SectionFFactorsState extends ConsumerState<SectionFFactors> {
  late final Set<String> _selected;
  String? _major;
  late final Map<String, String> _other;
  late final List<_Witness> _witnesses;
  bool _saving = false;

  @override
  void initState() {
    super.initState();
    final factors = widget.report.list('contributoryFactors');
    _selected = {for (final f in factors) s(f['factorCode'])};
    _major = factors.where((f) => f['isMajorFactor'] == true).map((f) => s(f['factorCode'])).firstOrNull;
    _other = {
      for (final f in factors)
        if (s(f['otherSpecify']).isNotEmpty) s(f['factorCode']): s(f['otherSpecify']),
    };
    _witnesses = [for (final w in widget.report.list('witnesses')) _Witness(w)];
  }

  void _toggle(String code) => setState(() {
        if (!_selected.remove(code)) {
          _selected.add(code);
        } else {
          if (_major == code) _major = null;
          _other.remove(code);
        }
      });

  /// Encircle ONE major factor; it is ticked as well.
  void _toggleMajor(String code) => setState(() {
        if (_major == code) {
          _major = null;
        } else {
          _selected.add(code);
          _major = code;
        }
      });

  Future<void> _removeWitness(_Witness w) async {
    final yes = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Remove witness?'),
        content: Text(w.surnameAndInitials.trim().isEmpty
            ? 'This witness will be removed from the report.'
            : "${w.surnameAndInitials.trim()}'s details will be removed from the report."),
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
    if (yes == true) setState(() => _witnesses.remove(w));
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    final body = {
      'factors': [
        for (final code in _selected)
          {
            'category': _all.where((d) => d.code == code).map((d) => d.category).firstOrNull ?? 'Human',
            'factorCode': code,
            'isMajorFactor': _major == code,
            'otherSpecify': orNull(_other[code] ?? ''),
          },
      ],
      'witnesses': [
        for (final w in _witnesses)
          if (w.surnameAndInitials.trim().isNotEmpty) w.toRequest(),
      ],
    };
    try {
      await ref.read(captureRepositoryProvider)
          .queueSection(ref.read(syncProvider.notifier), widget.report.id, 'F', 'Factors & witnesses', body);
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Section F saved')));
      widget.onSaved();
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable && !widget.readOnly;
    final majorLabel = _all.where((d) => d.code == _major).map((d) => d.label).firstOrNull;

    return SectionScaffold(
      letter: 'F',
      title: 'Factors & witnesses',
      editable: editable,
      saving: _saving,
      onSave: _save,
      saveLabel: 'Save & continue to G',
      children: [
        Container(
          margin: const EdgeInsets.only(bottom: 14),
          padding: const EdgeInsets.all(14),
          decoration: BoxDecoration(
            color: majorLabel == null ? CrColors.amberSoft : CrColors.accentSoft,
            borderRadius: BorderRadius.circular(16),
          ),
          child: Row(
            children: [
              Icon(majorLabel == null ? Icons.info_outline_rounded : Icons.star_rounded,
                  color: majorLabel == null ? CrColors.amberInk : CrColors.accent),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  majorLabel == null
                      ? 'Tick every factor that applies, then tap ☆ on the ONE major factor.'
                      : 'Major factor: $majorLabel',
                  style: TextStyle(
                    fontWeight: FontWeight.w600,
                    color: majorLabel == null ? CrColors.amberInk : CrColors.deep,
                  ),
                ),
              ),
            ],
          ),
        ),
        for (final (title, list) in [('Human factors', _human), ('Vehicle factors', _vehicle), ('Road & environmental', _road)])
          _FactorCard(
            title: title,
            factors: list,
            selected: _selected,
            major: _major,
            other: _other,
            onToggle: _toggle,
            onMajor: _toggleMajor,
          ),
        FormCard(
          title: 'Witnesses',
          trailing: editable
              ? TextButton.icon(
                  onPressed: () => setState(() => _witnesses.add(_Witness(const {}))),
                  icon: const Icon(Icons.person_add_alt_1_rounded, size: 18),
                  label: const Text('Add'),
                )
              : null,
          children: [
            if (_witnesses.isEmpty)
              const Text('No witnesses recorded.', style: TextStyle(color: CrColors.muted)),
            for (var i = 0; i < _witnesses.length; i++)
              _WitnessForm(
                key: _witnesses[i].key,
                index: i,
                w: _witnesses[i],
                onRemove: () => _removeWitness(_witnesses[i]),
                onChanged: () => setState(() {}),
              ),
          ],
        ),
      ],
    );
  }
}

class _FactorCard extends StatelessWidget {
  const _FactorCard({
    required this.title,
    required this.factors,
    required this.selected,
    required this.major,
    required this.other,
    required this.onToggle,
    required this.onMajor,
  });
  final String title;
  final List<_Factor> factors;
  final Set<String> selected;
  final String? major;
  final Map<String, String> other;
  final ValueChanged<String> onToggle;
  final ValueChanged<String> onMajor;

  @override
  Widget build(BuildContext context) {
    final count = factors.where((f) => selected.contains(f.code)).length;
    return Container(
      margin: const EdgeInsets.only(bottom: 14),
      decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(20)),
      clipBehavior: Clip.antiAlias,
      child: Theme(
        data: Theme.of(context).copyWith(dividerColor: Colors.transparent),
        child: ExpansionTile(
          initiallyExpanded: count > 0,
          tilePadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 2),
          title: Text(title, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
          subtitle: Text(count == 0 ? 'None ticked' : '$count ticked',
              style: TextStyle(fontSize: 12, color: count == 0 ? CrColors.muted : CrColors.accent)),
          children: [
            for (final f in factors) ...[
              _FactorRow(
                factor: f,
                ticked: selected.contains(f.code),
                isMajor: major == f.code,
                onToggle: () => onToggle(f.code),
                onMajor: () => onMajor(f.code),
              ),
              if (_otherCodes.values.contains(f.code) && selected.contains(f.code))
                Padding(
                  padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
                  child: LabeledField(
                    fieldKey: 'other-${f.code}',
                    label: 'Specify other',
                    value: other[f.code] ?? '',
                    onChanged: (v) => other[f.code] = v,
                  ),
                ),
            ],
            const SizedBox(height: 6),
          ],
        ),
      ),
    );
  }
}

class _FactorRow extends StatelessWidget {
  const _FactorRow({
    required this.factor,
    required this.ticked,
    required this.isMajor,
    required this.onToggle,
    required this.onMajor,
  });
  final _Factor factor;
  final bool ticked;
  final bool isMajor;
  final VoidCallback onToggle;
  final VoidCallback onMajor;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onToggle,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(8, 2, 6, 2),
        child: Row(
          children: [
            Checkbox(value: ticked, onChanged: (_) => onToggle()),
            Expanded(
              child: Text(factor.label,
                  style: TextStyle(fontSize: 14, fontWeight: ticked ? FontWeight.w600 : FontWeight.w400)),
            ),
            IconButton(
              tooltip: isMajor ? 'Major factor' : 'Mark as major factor',
              onPressed: onMajor,
              icon: Icon(isMajor ? Icons.star_rounded : Icons.star_outline_rounded,
                  color: isMajor ? CrColors.warning : CrColors.muted),
            ),
          ],
        ),
      ),
    );
  }
}

class _WitnessForm extends StatelessWidget {
  const _WitnessForm({super.key, required this.index, required this.w, required this.onRemove, required this.onChanged});
  final int index;
  final _Witness w;
  final VoidCallback onRemove;
  final VoidCallback onChanged;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(color: CrColors.surface, borderRadius: BorderRadius.circular(16)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              CircleAvatar(
                radius: 14,
                backgroundColor: CrColors.accentSoft,
                child: Text('${index + 1}', style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w700, color: CrColors.accent)),
              ),
              const SizedBox(width: 8),
              const Expanded(child: Text('Witness', style: TextStyle(fontWeight: FontWeight.w700))),
              IconButton(tooltip: 'Remove witness', onPressed: onRemove, icon: const Icon(Icons.delete_outline_rounded, color: CrColors.danger)),
            ],
          ),
          const SizedBox(height: 6),
          LabeledField(label: 'Surname & initials', value: w.surnameAndInitials, onChanged: (v) => w.surnameAndInitials = v),
          const SizedBox(height: 12),
          OptionGroup(
            label: 'ID type',
            showCodes: false,
            required: true,
            options: _idTypes,
            value: w.idType,
            onChanged: (v) {
              w.idType = v ?? 'SA ID';
              onChanged();
            },
          ),
          const SizedBox(height: 12),
          CrBoxes(
            key: ValueKey('id-${w.idType}'),
            label: w.idType == 'SA ID' ? 'ID number' : 'Passport / ID number',
            cells: 13,
            numeric: w.idType == 'SA ID',
            value: w.idNumber,
            onChanged: (v) => w.idNumber = v,
          ),
          const SizedBox(height: 12),
          LabeledField(label: 'Work or contact address', value: w.address, onChanged: (v) => w.address = v),
          const SizedBox(height: 12),
          SizedBox(
            width: 140,
            child: CrBoxes(label: 'Postal code', cells: 4, numeric: true, value: w.postalCode, onChanged: (v) => w.postalCode = v),
          ),
          const SizedBox(height: 12),
          CrBoxes(label: 'Cell', cells: 10, numeric: true, value: w.cell, onChanged: (v) => w.cell = v),
          const SizedBox(height: 12),
          CrBoxes(label: 'Other phone', cells: 10, numeric: true, value: w.otherPhone, onChanged: (v) => w.otherPhone = v),
          const SizedBox(height: 12),
          OptionGroup(
            label: 'Other phone is',
            showCodes: false,
            options: _phoneTypes,
            value: w.otherPhoneType.isEmpty ? null : w.otherPhoneType,
            onChanged: (v) {
              w.otherPhoneType = v ?? '';
              onChanged();
            },
          ),
        ],
      ),
    );
  }
}
