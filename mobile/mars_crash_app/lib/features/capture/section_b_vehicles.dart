import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/api_error.dart';
import '../../core/theme.dart';
import '../crash_reports/reports_repository.dart';
import '../scan/disc_info.dart';
import 'capture_models.dart';
import 'capture_repository.dart';

const _noDamage = '19';

class SectionBVehicles extends ConsumerStatefulWidget {
  const SectionBVehicles({super.key, required this.report, required this.onSaved, this.initialDisc});
  final ReportDetail report;
  final DiscInfo? initialDisc;
  final VoidCallback onSaved;

  @override
  ConsumerState<SectionBVehicles> createState() => _SectionBVehiclesState();
}

class _SectionBVehiclesState extends ConsumerState<SectionBVehicles> {
  late final List<VehicleDraft> _vehicles;
  int _current = 0;
  int _revision = 0; // bumps when values change from outside the fields (scan), to refresh them
  bool _saving = false;

  VehicleDraft get _v => _vehicles[_current];

  @override
  void initState() {
    super.initState();
    _vehicles = widget.report.vehicles.map(VehicleDraft.fromJson).toList()
      ..sort((a, b) => a.letter.compareTo(b.letter));
    if (_vehicles.isEmpty) _vehicles.add(VehicleDraft(letter: 'A'));
    if (widget.initialDisc != null) _applyDisc(_vehicles.first, widget.initialDisc!);
  }

  void _applyDisc(VehicleDraft v, DiscInfo d) {
    v
      ..licenceAndDisc = d.licenceNumber
      ..colourAndMake = d.colourAndMake
      ..model = d.model
      ..vin = d.vin;
    _revision++;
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

  void _toggleZone(String code) {
    setState(() {
      if (code == _noDamage) {
        _v.damageZones
          ..clear()
          ..add(_noDamage);
      } else {
        _v.damageZones.remove(_noDamage);
        if (!_v.damageZones.remove(code)) _v.damageZones.add(code);
      }
    });
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      await ref.read(captureRepositoryProvider).saveVehicles(widget.report.id, _vehicles);
      ref.invalidate(reportDetailProvider(widget.report.id));
      ref.invalidate(reportsProvider);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Section B saved')));
      widget.onSaved();
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(backgroundColor: CrColors.danger, content: Text(e.message)),
        );
      }
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable;
    final v = _v;
    final keyBase = '${v.letter}-$_revision';

    return Column(
      children: [
        Expanded(
          child: ListView(
            padding: const EdgeInsets.fromLTRB(20, 18, 20, 20),
            children: [
              Row(
                children: [
                  const Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text('SECTION B',
                            style: TextStyle(fontSize: 12, fontWeight: FontWeight.w700, letterSpacing: 1, color: CrColors.muted)),
                        Text('Vehicles', style: TextStyle(fontSize: 22, fontWeight: FontWeight.w700)),
                      ],
                    ),
                  ),
                  for (var i = 0; i < _vehicles.length; i++) ...[
                    _LetterChip(
                      letter: _vehicles[i].letter,
                      selected: i == _current,
                      onTap: () => setState(() => _current = i),
                    ),
                    const SizedBox(width: 6),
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
              _Card(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    const _Label('Licence & disc number'),
                    TextFormField(
                      key: ValueKey('lic-$keyBase'),
                      initialValue: v.licenceAndDisc,
                      enabled: editable,
                      textCapitalization: TextCapitalization.characters,
                      inputFormatters: [_UpperCase()],
                      style: mono(size: 20).copyWith(letterSpacing: 3),
                      decoration: const InputDecoration(hintText: 'e.g. JHB482GP'),
                      onChanged: (s) => v.licenceAndDisc = s,
                    ),
                    const SizedBox(height: 14),
                    Row(
                      children: [
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              const _Label('Colour & make'),
                              TextFormField(
                                key: ValueKey('cm-$keyBase'),
                                initialValue: v.colourAndMake,
                                enabled: editable,
                                textCapitalization: TextCapitalization.words,
                                onChanged: (s) => v.colourAndMake = s,
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              const _Label('Model'),
                              TextFormField(
                                key: ValueKey('mo-$keyBase'),
                                initialValue: v.model,
                                enabled: editable,
                                textCapitalization: TextCapitalization.words,
                                onChanged: (s) => v.model = s,
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 14),
                    const _Label('VIN'),
                    TextFormField(
                      key: ValueKey('vin-$keyBase'),
                      initialValue: v.vin,
                      enabled: editable,
                      maxLength: 17,
                      inputFormatters: [_UpperCase()],
                      style: mono(size: 16, weight: FontWeight.w600),
                      decoration: const InputDecoration(counterText: ''),
                      onChanged: (s) => v.vin = s,
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 14),
              _Card(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        const Expanded(child: Text('Damage', style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700))),
                        Text(
                          v.damageZones.contains(_noDamage)
                              ? 'No damage'
                              : '${v.damageZones.length} of 13 zones',
                          style: const TextStyle(fontSize: 12, color: CrColors.muted),
                        ),
                      ],
                    ),
                    const SizedBox(height: 4),
                    const Text('Zone numbers as on the CR1 vehicle diagram',
                        style: TextStyle(fontSize: 12, color: CrColors.muted)),
                    const SizedBox(height: 12),
                    GridView.count(
                      crossAxisCount: 7,
                      shrinkWrap: true,
                      physics: const NeverScrollableScrollPhysics(),
                      mainAxisSpacing: 6,
                      crossAxisSpacing: 6,
                      children: [
                        for (var z = 1; z <= 13; z++)
                          _ZoneChip(
                            label: '$z',
                            selected: v.damageZones.contains('$z'),
                            onTap: editable ? () => _toggleZone('$z') : null,
                          ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    _ZoneChip(
                      label: '19 · No damage',
                      wide: true,
                      selected: v.damageZones.contains(_noDamage),
                      onTap: editable ? () => _toggleZone(_noDamage) : null,
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
        if (editable)
          Container(
            decoration: const BoxDecoration(
              color: Colors.white,
              border: Border(top: BorderSide(color: CrColors.divider)),
            ),
            child: SafeArea(
              top: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 12, 20, 12),
                child: FilledButton(
                  onPressed: _saving ? null : _save,
                  child: _saving
                      ? const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2.4, color: Colors.white))
                      : const Text('Save & continue to C'),
                ),
              ),
            ),
          ),
      ],
    );
  }
}

class _UpperCase extends TextInputFormatter {
  @override
  TextEditingValue formatEditUpdate(TextEditingValue oldValue, TextEditingValue newValue) =>
      newValue.copyWith(text: newValue.text.toUpperCase());
}

class _Card extends StatelessWidget {
  const _Card({required this.child});
  final Widget child;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.all(16),
        decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(20)),
        child: child,
      );
}

class _Label extends StatelessWidget {
  const _Label(this.text);
  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.only(bottom: 6),
        child: Text(text, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
      );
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
              child: Text(letter,
                  style: TextStyle(fontWeight: FontWeight.w700, color: selected ? Colors.white : CrColors.label)),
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
                    Text('Scan licence disc',
                        style: TextStyle(color: Colors.white, fontSize: 15, fontWeight: FontWeight.w600)),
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

class _ZoneChip extends StatelessWidget {
  const _ZoneChip({required this.label, required this.selected, required this.onTap, this.wide = false});
  final String label;
  final bool selected;
  final VoidCallback? onTap;
  final bool wide;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      selected: selected,
      child: Material(
        color: selected ? CrColors.warning : CrColors.field,
        borderRadius: BorderRadius.circular(10),
        child: InkWell(
          borderRadius: BorderRadius.circular(10),
          onTap: onTap,
          child: SizedBox(
            height: 44,
            width: wide ? double.infinity : null,
            child: Center(
              child: Text(
                label,
                style: TextStyle(
                  fontWeight: FontWeight.w700,
                  fontSize: 14,
                  color: selected ? Colors.white : CrColors.label,
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
