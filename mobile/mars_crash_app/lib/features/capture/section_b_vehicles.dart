import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../scan/disc_info.dart';
import '../sync/sync_controller.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'form_kit.dart';
import 'lookups.dart';
import 'vehicle_damage_diagram.dart';

const _noDamage = '19';

// CR1 option lists (codes as printed; same as the web).
const _regCountry = [CodeOption('1', 'RSA'), CodeOption('2', 'Other')];
const _specialFunction = [
  CodeOption('1', 'None'), CodeOption('2', 'Taxi'), CodeOption('3', 'Bus'), CodeOption('4', 'Police'),
  CodeOption('5', 'Military'), CodeOption('6', 'EMS'), CodeOption('99', 'Unknown'), CodeOption('98', 'Other'),
];
const _manoeuvre = [
  CodeOption('1', 'Turning right'), CodeOption('2', 'Turning left'), CodeOption('3', 'U-turn'),
  CodeOption('4', 'Enter traffic flow'), CodeOption('5', 'Merging'), CodeOption('6', 'Diverging'),
  CodeOption('7', 'Overtaking: pass right'), CodeOption('8', 'Overtaking: pass left'),
  CodeOption('9', 'Travelling straight'), CodeOption('10', 'Reversing'), CodeOption('11', 'Sudden start'),
  CodeOption('12', 'Sudden stop'), CodeOption('13', 'Busy parking'), CodeOption('14', 'Changing lane'),
  CodeOption('15', 'Swerving'), CodeOption('16', 'Slowing down'), CodeOption('17', 'Avoiding object'),
  CodeOption('18', 'Stationary'), CodeOption('19', 'Parking / parked'), CodeOption('99', 'Other'),
];
const _position = [
  CodeOption('1', 'Correct road lane'), CodeOption('2', 'Wrong road lane'), CodeOption('3', 'Wrong side of road'),
  CodeOption('4', 'Road shoulder'), CodeOption('5', 'On-road parking bay'), CodeOption('6', 'Off-road parking bay'),
];
const _grade = [
  CodeOption('1', 'Flat'), CodeOption('2', 'Uphill'), CodeOption('3', 'Downhill'),
  CodeOption('4', 'Steep uphill'), CodeOption('5', 'Steep downhill'),
];
const _yesNo = [CodeOption('1', 'Yes'), CodeOption('2', 'No')];
const _yesNoUnknown = [CodeOption('1', 'Yes'), CodeOption('2', 'No'), CodeOption('99', 'Unknown')];
// Codes below are assumed (not on the web form yet): check against the paper CR1.
const _use = [CodeOption('1', 'Private'), CodeOption('2', 'Business')];
const _lights = [CodeOption('1', 'On'), CodeOption('2', 'Off'), CodeOption('99', 'Unknown')];
const _damage = [
  CodeOption('1', 'Right front'), CodeOption('2', 'Right mid-front'), CodeOption('3', 'Right mid-back'),
  CodeOption('4', 'Back right'), CodeOption('5', 'Back centre'), CodeOption('6', 'Back left'),
  CodeOption('7', 'Left mid-back'), CodeOption('8', 'Left mid-front'), CodeOption('9', 'Left front'),
  CodeOption('10', 'Front centre'), CodeOption('11', 'Bonnet'), CodeOption('12', 'Roof'), CodeOption('13', 'Boot'),
  CodeOption('14', 'Multiple'), CodeOption('15', 'Caught fire'), CodeOption('16', 'Rolled'),
  CodeOption('17', 'Undercarriage'), CodeOption('18', 'Damage, no detail'), CodeOption('20', 'Windscreen / windows'),
  CodeOption('21', 'Wheel / rim'), CodeOption('19', 'No damage'),
];

/// Section B · vehicles (CR1 pages 1, 2 & 4): every field the API takes.
class SectionBVehicles extends ConsumerStatefulWidget {
  const SectionBVehicles({super.key, required this.report, required this.onSaved, this.initialDisc, this.readOnly = false});
  final ReportDetail report;
  final bool readOnly;
  final DiscInfo? initialDisc;
  final VoidCallback onSaved;

  @override
  ConsumerState<SectionBVehicles> createState() => _SectionBVehiclesState();
}

class _SectionBVehiclesState extends ConsumerState<SectionBVehicles> {
  late final List<VehicleDraft> _vehicles;
  int _current = 0;
  int _rev = 0; // bumps when values change from outside the fields (scan)
  bool _saving = false;

  VehicleDraft get _v => _vehicles[_current];

  @override
  void initState() {
    super.initState();
    _vehicles = widget.report.vehicles.map(VehicleDraft.fromJson).toList()..sort((a, b) => a.letter.compareTo(b.letter));
    if (_vehicles.isEmpty) _vehicles.add(VehicleDraft(letter: 'A'));
    if (widget.initialDisc != null) _applyDisc(_vehicles.first, widget.initialDisc!);
  }

  void _applyDisc(VehicleDraft v, DiscInfo d) {
    v.v
      ..['licenceAndDiscNumber'] = d.licenceNumber
      ..['colourAndMake'] = d.colourAndMake
      ..['model'] = d.model
      ..['vinNumber'] = d.vin;
    _rev++;
  }

  Future<void> _scan() async {
    final disc = await context.push<DiscInfo>('/scan');
    if (disc == null || !mounted) return;
    setState(() => _applyDisc(_v, disc));
  }

  void _addVehicle() {
    final next = String.fromCharCode('A'.codeUnitAt(0) + _vehicles.length);
    if (next.compareTo('O') > 0) return; // P and Q are pedestrians on the CR1
    setState(() {
      _vehicles.add(VehicleDraft(letter: next));
      _current = _vehicles.length - 1;
    });
  }

  void _toggleZone(String code) => setState(() {
        final z = _v.damageZones;
        if (z.remove(code)) return;
        if (code == _noDamage) {
          z
            ..clear()
            ..add(_noDamage);
        } else {
          z
            ..remove(_noDamage)
            ..add(code);
        }
      });

  void _pick(String key, String? code, {String? clearKey, List<String> keepFor = const []}) => setState(() {
        _v.v[key] = code ?? '';
        if (clearKey != null && !keepFor.contains(code)) _v.v[clearKey] = '';
      });

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      await ref.read(captureRepositoryProvider).queueVehicles(ref.read(syncProvider.notifier), widget.report.id, _vehicles);
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Section B saved')));
      widget.onSaved();
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Widget _text(String key, String label, {bool upper = true, int maxLines = 1, String? hint}) => LabeledField(
        fieldKey: '${_v.letter}-$key-$_rev',
        label: label,
        value: _v[key],
        upper: upper,
        maxLines: maxLines,
        hint: hint,
        onChanged: (s) => _v.v[key] = s,
      );

  Widget _boxes(String key, String label, int cells, {bool numeric = false, bool dg = false}) => CrBoxes(
        key: ValueKey('${_v.letter}-$key-$_rev'),
        label: label,
        cells: cells,
        numeric: numeric,
        value: dg ? (_v.dg[key] ?? '') : _v[key],
        onChanged: (s) => dg ? (_v.dg[key] = s) : (_v.v[key] = s),
      );

  Widget _choice(String label, String key, List<CodeOption> options, {String? specifyKey, List<String> specifyFor = const []}) {
    final value = _v[key];
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        OptionGroup(
          label: label,
          options: options,
          value: value.isEmpty ? null : value,
          onChanged: (c) => _pick(key, c, clearKey: specifyKey, keepFor: specifyFor),
        ),
        if (specifyKey != null && specifyFor.contains(value)) ...[
          const SizedBox(height: 10),
          _text(specifyKey, 'Specify'),
        ],
      ],
    );
  }

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable && !widget.readOnly;
    final lookups = ref.watch(lookupsProvider).value;
    final v = _v;
    final carried = v.dg['dangerousGoodsCarriedCode'] ?? '';

    return SectionScaffold(
      letter: 'B',
      title: 'Vehicles',
      editable: editable,
      saving: _saving,
      onSave: _save,
      saveLabel: 'Save & continue to C',
      children: [
        // Vehicle switcher
        Row(
          children: [
            for (var i = 0; i < _vehicles.length; i++) ...[
              _LetterChip(letter: _vehicles[i].letter, selected: i == _current, onTap: () => setState(() => _current = i)),
              const SizedBox(width: 8),
            ],
            if (editable)
              Tooltip(
                message: 'Add vehicle',
                child: InkWell(
                  borderRadius: BorderRadius.circular(12),
                  onTap: _addVehicle,
                  child: Container(
                    width: 44,
                    height: 44,
                    decoration: BoxDecoration(
                      borderRadius: BorderRadius.circular(12),
                      border: Border.all(color: const Color(0xFFA9B6A0), width: 1.5),
                    ),
                    child: const Icon(Icons.add_rounded, color: CrColors.label, size: 20),
                  ),
                ),
              ),
          ],
        ),
        const SizedBox(height: 14),
        if (editable) ...[
          _ScanBanner(onTap: _scan),
          const SizedBox(height: 14),
        ],
        FormCard(title: 'Vehicle ${v.letter} · identity', children: [
          if (lookups != null && lookups.vehicleTypes.isNotEmpty)
            OptionGroup(
              label: 'Vehicle type',
              options: lookups.vehicleTypes,
              value: v['vehicleTypeCode'].isEmpty ? null : v['vehicleTypeCode'],
              onChanged: (c) => _pick('vehicleTypeCode', c, clearKey: 'vehicleTypeOther', keepFor: const ['98']),
            )
          else
            SizedBox(width: 110, child: _boxes('vehicleTypeCode', 'Vehicle type code', 2, numeric: true)),
          if (v['vehicleTypeCode'] == '98') _text('vehicleTypeOther', 'Other vehicle type'),
          _choice('Registration country', 'registrationCountryCode', _regCountry),
          _boxes('licenceAndDiscNumber', 'Licence & disc number', 10),
          FieldRow(left: _text('colourAndMake', 'Colour & make'), right: _text('model', 'Model')),
          _boxes('vinNumber', 'VIN', 17),
          _text('trailerLicenceNumbers', 'Trailer licence number(s)'),
        ]),
        FormCard(title: 'Use & licensing', children: [
          _choice('Special function', 'specialFunctionCode', _specialFunction,
              specifyKey: 'specialFunctionOther', specifyFor: const ['98', '99']),
          _choice('Carried passengers for reward', 'carriedPassengersForRewardCode', _yesNo),
          _choice("Driver's licence fits vehicle", 'driverLicenceFitsVehicleCode', _yesNoUnknown),
          _choice('Private or business use', 'privateOrBusinessUseCode', _use),
          _text('breakdownCompanyDetails', 'Breakdown / towing company', maxLines: 2),
        ]),
        FormCard(title: 'Before the crash', children: [
          _choice('Position', 'positionBeforeCrashCode', _position),
          _choice('Manoeuvre', 'manoeuvreCode', _manoeuvre, specifyKey: 'manoeuvreOther', specifyFor: const ['99']),
          _choice('Road segment grade', 'roadSegmentGradeCode', _grade),
        ]),
        FormCard(
          title: 'Damage',
          trailing: Text(
            v.damageZones.contains(_noDamage) ? 'No damage' : '${v.damageZones.length} marked',
            style: const TextStyle(fontSize: 12, color: CrColors.muted),
          ),
          children: [
            VehicleDamageDiagram(selected: v.damageZones, onToggle: _toggleZone, editable: editable),
            const Text('Tap the area that was hit. Front of the vehicle is on the left.',
                textAlign: TextAlign.center, style: TextStyle(fontSize: 12, color: CrColors.muted)),
            MultiOptionGroup(
              label: 'Other damage',
              options: [for (final o in _damage) if ((int.tryParse(o.code) ?? 0) >= 14) o],
              values: v.damageZones,
              onToggle: _toggleZone,
            ),
            if (v.damageZones.any((z) => (int.tryParse(z) ?? 0) <= 13))
              Wrap(
                spacing: 6,
                runSpacing: 6,
                children: [
                  for (final o in _damage)
                    if ((int.tryParse(o.code) ?? 0) <= 13 && v.damageZones.contains(o.code))
                      Chip(
                        label: Text('${o.code} · ${o.label}', style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
                        backgroundColor: CrColors.amberSoft,
                        side: BorderSide.none,
                        onDeleted: editable ? () => _toggleZone(o.code) : null,
                      ),
                ],
              ),
          ],
        ),
        FormCard(title: 'Special observations', children: [
          _choice('Tyre burst observed', 'tyreBurstObservedCode', _yesNoUnknown),
          _choice('Vehicle lights', 'vehicleLightsConditionCode', _lights),
          _text('specialObservationComment', 'Comment', upper: false, maxLines: 3),
        ]),
        FormCard(title: 'Dangerous goods', children: [
          OptionGroup(
            label: 'Dangerous goods carried',
            options: _yesNo,
            value: carried.isEmpty ? null : carried,
            onChanged: (c) => setState(() => v.dg['dangerousGoodsCarriedCode'] = c ?? ''),
          ),
          if (carried == '1') ...[
            OptionGroup(
              label: 'Spillage observed',
              options: _yesNoUnknown,
              value: (v.dg['spillageObservedCode'] ?? '').isEmpty ? null : v.dg['spillageObservedCode'],
              onChanged: (c) => setState(() => v.dg['spillageObservedCode'] = c ?? ''),
            ),
            OptionGroup(
              label: 'Vapour observed',
              options: _yesNoUnknown,
              value: (v.dg['vapourObservedCode'] ?? '').isEmpty ? null : v.dg['vapourObservedCode'],
              onChanged: (c) => setState(() => v.dg['vapourObservedCode'] = c ?? ''),
            ),
            OptionGroup(
              label: 'Placard displayed',
              options: _yesNoUnknown,
              value: (v.dg['placardDisplayedCode'] ?? '').isEmpty ? null : v.dg['placardDisplayedCode'],
              onChanged: (c) => setState(() => v.dg['placardDisplayedCode'] = c ?? ''),
            ),
            SizedBox(width: 160, child: _boxes('unNumber', 'UN number', 4, numeric: true, dg: true)),
            LabeledField(
              fieldKey: '${v.letter}-dgCompany-$_rev',
              label: 'Company name',
              value: v.dg['companyName'] ?? '',
              onChanged: (s) => v.dg['companyName'] = s,
            ),
            LabeledField(
              fieldKey: '${v.letter}-dgEms-$_rev',
              label: 'Emergency services activated',
              value: v.dg['emergencyServicesActivated'] ?? '',
              onChanged: (s) => v.dg['emergencyServicesActivated'] = s,
            ),
          ],
        ]),
      ],
    );
  }
}

class _LetterChip extends StatelessWidget {
  const _LetterChip({required this.letter, required this.selected, required this.onTap});
  final String letter;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      selected: selected,
      label: 'Vehicle $letter',
      child: Material(
        color: selected ? CrColors.ink : Colors.white,
        borderRadius: BorderRadius.circular(12),
        child: InkWell(
          borderRadius: BorderRadius.circular(12),
          onTap: onTap,
          child: SizedBox(
            width: 44,
            height: 44,
            child: Center(
              child: Text(letter, style: TextStyle(fontWeight: FontWeight.w700, color: selected ? Colors.white : CrColors.label)),
            ),
          ),
        ),
      ),
    );
  }
}

class _ScanBanner extends StatelessWidget {
  const _ScanBanner({required this.onTap});
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: CrColors.deep,
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Row(
            children: [
              Container(
                width: 44,
                height: 44,
                decoration: BoxDecoration(color: CrColors.deepRaised, borderRadius: BorderRadius.circular(14)),
                child: const Icon(Icons.qr_code_scanner_rounded, color: Colors.white),
              ),
              const SizedBox(width: 12),
              const Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Scan licence disc', style: TextStyle(color: Colors.white, fontSize: 15, fontWeight: FontWeight.w600)),
                    SizedBox(height: 2),
                    Text('Fills licence number, make, model, colour and VIN',
                        style: TextStyle(color: CrColors.mint, fontSize: 12)),
                  ],
                ),
              ),
              const Icon(Icons.chevron_right_rounded, color: Colors.white),
            ],
          ),
        ),
      ),
    );
  }
}
