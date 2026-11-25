import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/theme.dart';
import 'form_kit.dart';
import 'lookups.dart';
import 'person_draft.dart';

// CR1 pages 1, 3 & 4 option lists (codes as printed; same as the web).
const _idTypes = [CodeOption('SA ID', 'SA ID'), CodeOption('Passport', 'Passport'), CodeOption('Other', 'Other')];
const _population = [
  CodeOption('1', 'Black African'), CodeOption('2', 'Coloured'), CodeOption('3', 'Indian / Asian'),
  CodeOption('4', 'White'), CodeOption('98', 'Other'), CodeOption('99', 'Unknown'),
];
const _gender = [CodeOption('1', 'Male'), CodeOption('2', 'Female'), CodeOption('99', 'Unknown')];
const _licenceType = [CodeOption('Dl', 'DL · driving'), CodeOption('Ll', 'LL · learner'), CodeOption('None', 'None')];
const _prdp = [CodeOption('1', 'Passengers'), CodeOption('2', 'Goods'), CodeOption('3', 'Dangerous goods')];
const _seatbelt = [
  CodeOption('1', 'Seatbelt used'), CodeOption('2', 'Seatbelt not used'), CodeOption('3', 'Helmet used'),
  CodeOption('4', 'Helmet not used'), CodeOption('99', 'Unknown'),
];
const _helmet = [CodeOption('3', 'Helmet used'), CodeOption('4', 'Helmet not used'), CodeOption('99', 'Unknown')];
const _yesNoUnknown = [CodeOption('1', 'Yes'), CodeOption('2', 'No'), CodeOption('99', 'Unknown')];
const _yesNo = [CodeOption('1', 'Yes'), CodeOption('2', 'No')];
const _test = [CodeOption('1', 'Test given'), CodeOption('2', 'Not given'), CodeOption('3', 'Refused')];
const _seating = [CodeOption('1', 'Front'), CodeOption('2', 'Rear'), CodeOption('98', 'Other'), CodeOption('99', 'Unknown')];
const _childRestraint = [
  CodeOption('1', 'Yes'), CodeOption('2', 'No'), CodeOption('3', 'Available, not used'), CodeOption('99', 'Unknown'),
];
const _pedPosition = [
  CodeOption('1', 'Roadway'), CodeOption('2', 'Sidewalk / verge'), CodeOption('3', 'Shoulder of road'), CodeOption('4', 'Median'),
];
const _pedLocation = [
  CodeOption('1', 'Within marked crossing'), CodeOption('2', 'Within 50 m of crossing'), CodeOption('3', 'Not at crossing'),
];
const _pedMovement = [CodeOption('1', 'Facing traffic'), CodeOption('2', 'Back to traffic'), CodeOption('3', 'Crossing road')];
const _pedAction = [
  CodeOption('1', 'Walking'), CodeOption('2', 'Running'), CodeOption('3', 'Standing'), CodeOption('4', 'Playing'),
  CodeOption('5', 'Sitting'), CodeOption('6', 'Lying down'), CodeOption('7', 'Working'), CodeOption('98', 'Other'),
];
const _clothing = [
  CodeOption('1', 'Light'), CodeOption('2', 'Dark'), CodeOption('3', 'Light & dark'), CodeOption('4', 'Reflective'),
  CodeOption('98', 'Other'),
];
const _pedManoeuvre = [
  CodeOption('1', 'Crossing on pedestrian crossing'), CodeOption('2', 'Crossing not on crossing'),
  CodeOption('3', 'Walking on carriageway'), CodeOption('4', 'Standing on carriageway'),
  CodeOption('98', 'Other'), CodeOption('99', 'Unknown'),
];
const _phoneType = [CodeOption('H', 'Home'), CodeOption('W', 'Work')];
const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

/// Full-screen editor for one person. Edits the draft in place.
class PersonEditor extends ConsumerStatefulWidget {
  const PersonEditor({super.key, required this.person, required this.vehicleLetters, required this.editable});
  final PersonDraft person;
  final List<String> vehicleLetters;
  final bool editable;

  @override
  ConsumerState<PersonEditor> createState() => _PersonEditorState();
}

class _PersonEditorState extends ConsumerState<PersonEditor> {
  PersonDraft get p => widget.person;

  Widget _text(String key, String label, {int maxLines = 1, bool upper = true}) => LabeledField(
        fieldKey: 'p-$key',
        label: label,
        value: p[key],
        maxLines: maxLines,
        upper: upper,
        onChanged: (s) => p.v[key] = s,
      );

  Widget _choice(String label, List<CodeOption> options, String key, {Map<String, String>? map, bool codes = true}) {
    final m = map ?? p.v;
    final value = m[key] ?? '';
    return OptionGroup(
      label: label,
      options: options,
      showCodes: codes,
      value: value.isEmpty ? null : value,
      onChanged: (c) => setState(() => m[key] = c ?? ''),
    );
  }

  Future<void> _date(String key, String label, {bool future = false}) async {
    final current = DateTime.tryParse(p.lic[key] ?? '');
    final d = await showDatePicker(
      context: context,
      initialDate: current ?? DateTime.now(),
      firstDate: DateTime(1950),
      lastDate: future ? DateTime(2100) : DateTime.now(),
      helpText: label,
    );
    if (d != null) {
      setState(() => p.lic[key] = '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}');
    }
  }

  String _dateText(String key) {
    final d = DateTime.tryParse(p.lic[key] ?? '');
    return d == null ? 'Choose date' : '${d.day} ${_months[d.month - 1]} ${d.year}';
  }

  @override
  Widget build(BuildContext context) {
    final lookups = ref.watch(lookupsProvider).value;
    final severity = lookups?.injurySeverity ?? const [];
    final licenceCodes = lookups?.licenceCodes ?? const [];
    final isDriver = p.kind == PersonKind.driver;
    final isPassenger = p.kind == PersonKind.passenger;
    final pedSide = p.kind.isPedestrianSide;
    final hasLicence = isDriver && p.lic['licenceType'] != 'None';

    return Scaffold(
      appBar: AppBar(
        title: Text('${p.kind.apiName} ${p.partyCode}', style: const TextStyle(fontSize: 17, fontWeight: FontWeight.w700)),
        actions: [
          Padding(
            padding: const EdgeInsets.only(right: 12),
            child: FilledButton(
              style: FilledButton.styleFrom(minimumSize: const Size(0, 40), padding: const EdgeInsets.symmetric(horizontal: 18)),
              onPressed: () => Navigator.pop(context, true),
              child: const Text('Done'),
            ),
          ),
        ],
      ),
      body: AbsorbPointer(
        absorbing: !widget.editable,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
          children: [
            FormCard(title: 'On the form', children: [
              if (pedSide)
                OptionGroup(
                  label: 'Role',
                  showCodes: false,
                  required: true,
                  options: const [CodeOption('Pedestrian', 'Pedestrian'), CodeOption('Bicyclist', 'Bicyclist')],
                  value: p.kind.apiName,
                  onChanged: (c) => setState(() => p.kind = PersonKind.parse(c)),
                ),
              if (!pedSide)
                OptionGroup(
                  label: isDriver ? 'Driver of vehicle' : 'Passenger in vehicle',
                  showCodes: false,
                  required: true,
                  options: [for (final l in widget.vehicleLetters) CodeOption(l, 'Vehicle $l')],
                  value: p.vehicleLetter,
                  onChanged: (c) => setState(() => p.vehicleLetter = c ?? p.vehicleLetter),
                ),
              if (isPassenger) _choice('Seating position', _seating, 'seatingPositionCode'),
            ]),
            FormCard(title: 'Identity', children: [
              _choice('ID type', _idTypes, 'idType', codes: false),
              CrBoxes(
                key: ValueKey('id-${p['idType']}'),
                label: p['idType'] == 'SA ID' ? 'ID number' : 'Passport / ID number',
                cells: 13,
                numeric: p['idType'] == 'SA ID',
                value: p['idNumber'],
                onChanged: (s) => p.v['idNumber'] = s,
              ),
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SizedBox(
                    width: 110,
                    child: CrBoxes(label: 'Age', cells: 3, numeric: true, value: p['age'], onChanged: (s) => p.v['age'] = s),
                  ),
                  const SizedBox(width: 12),
                  Expanded(child: _text('countryOfOrigin', 'Country of origin of ID')),
                ],
              ),
              if (isDriver) _text('nationality', 'Nationality'),
              FieldRow(left: _text('surname', 'Surname'), right: _text('initials', 'Initials')),
              _text('fullNames', 'Full names'),
            ]),
            FormCard(title: 'Contact', children: [
              _text('residentialAddress', isDriver ? 'Residential / home address' : 'Home / contact address', maxLines: 2),
              CrBoxes(label: 'Cell phone', cells: 10, numeric: true, value: p['cellPhone'], onChanged: (s) => p.v['cellPhone'] = s),
              CrBoxes(label: 'Other number', cells: 10, numeric: true, value: p['otherPhone'], onChanged: (s) => p.v['otherPhone'] = s),
              _choice('Other number is', _phoneType, 'otherPhoneType', codes: false),
              if (isDriver) _text('workAddress', 'Work / contact address', maxLines: 2),
            ]),
            FormCard(title: 'About the person', children: [
              _choice('Population group', _population, 'populationGroupCode'),
              _choice('Gender', _gender, 'genderCode'),
            ]),
            if (isDriver)
              FormCard(title: 'Licence', children: [
                _choice('Licence type', _licenceType, 'licenceType', map: p.lic, codes: false),
                if (hasLicence) ...[
                  CrBoxes(
                    key: const ValueKey('licNo'),
                    label: 'Licence number',
                    cells: 12,
                    value: p.lic['licenceNumber'] ?? '',
                    onChanged: (s) => p.lic['licenceNumber'] = s,
                  ),
                  PickerField(
                    label: 'Date of issue',
                    text: _dateText('issueDate'),
                    icon: Icons.calendar_today_outlined,
                    onTap: () => _date('issueDate', 'Licence date of issue'),
                  ),
                  if (licenceCodes.isNotEmpty) _choice('Licence code', licenceCodes, 'licenceCode', map: p.lic, codes: false),
                  LabeledField(
                    fieldKey: 'licOther',
                    label: 'Other licence code',
                    value: p.lic['licenceCodeOther'] ?? '',
                    onChanged: (s) => p.lic['licenceCodeOther'] = s,
                  ),
                  _choice('PrDP code', _prdp, 'prPdCode', map: p.lic),
                  if ((p.lic['prPdCode'] ?? '').isNotEmpty)
                    PickerField(
                      label: 'PrDP expiry date',
                      text: _dateText('prPdExpiryDate'),
                      icon: Icons.event_outlined,
                      onTap: () => _date('prPdExpiryDate', 'PrDP expiry date', future: true),
                    ),
                ],
              ]),
            FormCard(title: 'Injury', children: [
              if (severity.isNotEmpty) _choice('Severity of injury', severity, 'injurySeverityCode'),
              _text('ambulanceAndHospital', 'Ambulance service, driver, ref no. & hospital', maxLines: 2),
              if (!pedSide) _choice('Seatbelt / helmet', _seatbelt, 'seatbeltHelmetCode'),
              if (p.kind == PersonKind.bicyclist) _choice('Helmet', _helmet, 'seatbeltHelmetCode'),
              if (isPassenger) _choice('Child restraint', _childRestraint, 'childRestraintCode'),
            ]),
            if (isDriver)
              FormCard(title: 'Alcohol & drugs', children: [
                _choice('Alcohol use suspected', _yesNoUnknown, 'alcoholSuspectedCode'),
                _choice('Alcohol test', _test, 'alcoholTestCode'),
                _choice('Drug use suspected', _yesNoUnknown, 'drugSuspectedCode'),
                _choice('Drug test', _test, 'drugTestCode'),
                YesNo(
                  label: 'Any passengers or pedestrians?',
                  value: p.anyPassengersOrPedestrians,
                  onChanged: (b) => setState(() => p.anyPassengersOrPedestrians = b),
                ),
              ])
            else
              FormCard(title: 'Liquor / drugs', children: [
                _choice('Liquor / drug use suspected', _yesNo, 'alcoholSuspectedCode'),
                _choice('Liquor / drug tested', _yesNo, 'alcoholTestCode'),
              ]),
            if (pedSide)
              FormCard(title: p.kind == PersonKind.bicyclist ? 'Bicyclist' : 'Pedestrian', children: [
                _choice('Position', _pedPosition, 'positionCode', map: p.ped),
                _choice('Location', _pedLocation, 'locationCode', map: p.ped),
                _choice('Movement', _pedMovement, 'manoeuvreCode', map: p.ped),
                _choice('Action', _pedAction, 'actionCode', map: p.ped),
                if (p.ped['actionCode'] == '98')
                  LabeledField(fieldKey: 'actOther', label: 'Other action', value: p.ped['actionOther'] ?? '', onChanged: (s) => p.ped['actionOther'] = s),
                _choice('Clothing colour', _clothing, 'clothingColourCode', map: p.ped),
                if (p.ped['clothingColourCode'] == '98')
                  LabeledField(fieldKey: 'clOther', label: 'Other clothing', value: p.ped['clothingOther'] ?? '', onChanged: (s) => p.ped['clothingOther'] = s),
                _choice('Pedestrian manoeuvre', _pedManoeuvre, 'pedestrianManoeuvreCode', map: p.ped),
              ]),
          ],
        ),
      ),
    );
  }
}

/// Compact tile shown in the section list; opens the editor.
class PersonTile extends ConsumerWidget {
  const PersonTile({super.key, required this.person, required this.onTap, required this.onRemove, required this.editable});
  final PersonDraft person;
  final VoidCallback onTap;
  final VoidCallback onRemove;
  final bool editable;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final p = person;
    final severity = ref.watch(lookupsProvider).value?.injurySeverity ?? const [];
    final sevLabel = severity.where((o) => o.code == p['injurySeverityCode']).map((o) => o.label).firstOrNull;
    final fatal = p['injurySeverityCode'] == '1';
    final details = [
      if (!p.kind.isPedestrianSide) 'Vehicle ${p.vehicleLetter}',
      if (p['idNumber'].isNotEmpty) 'ID ${p['idNumber']}',
      if (p['age'].isNotEmpty) '${p['age']} yrs',
    ].join(' · ');

    return Material(
      color: CrColors.surface,
      borderRadius: BorderRadius.circular(16),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(12, 10, 4, 10),
          child: Row(
            children: [
              Container(
                width: 40,
                height: 40,
                decoration: BoxDecoration(color: CrColors.accentSoft, borderRadius: BorderRadius.circular(12)),
                alignment: Alignment.center,
                child: Text(p.partyCode, style: mono(size: 15, color: CrColors.accent)),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(p.displayName, maxLines: 1, overflow: TextOverflow.ellipsis,
                        style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
                    if (details.isNotEmpty)
                      Text(details, maxLines: 1, overflow: TextOverflow.ellipsis,
                          style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                    if (sevLabel != null) ...[
                      const SizedBox(height: 4),
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                        decoration: BoxDecoration(
                          color: fatal ? const Color(0xFFFBEDEB) : CrColors.field,
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: Text(sevLabel,
                            style: TextStyle(fontSize: 11, fontWeight: FontWeight.w700, color: fatal ? CrColors.danger : CrColors.label)),
                      ),
                    ],
                  ],
                ),
              ),
              if (editable)
                IconButton(
                  tooltip: 'Remove',
                  onPressed: onRemove,
                  icon: const Icon(Icons.delete_outline_rounded, color: CrColors.danger),
                ),
              const Icon(Icons.chevron_right_rounded, color: CrColors.muted),
            ],
          ),
        ),
      ),
    );
  }
}
