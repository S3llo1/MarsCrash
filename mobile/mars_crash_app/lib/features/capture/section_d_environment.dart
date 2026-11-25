import 'dart:io';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/theme.dart';
import '../attachments/attachments_repository.dart';
import '../sync/sync_controller.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'form_kit.dart';
import 'sketch_screen.dart';

// CR1 page 2 option lists, codes exactly as printed (same as the web).
const _light = [
  CodeOption('1', 'Daylight (N/A)'), CodeOption('2', 'Night + street lights'),
  CodeOption('3', 'Night + NO street lights'), CodeOption('4', 'Sunset'), CodeOption('5', 'Sunrise'),
  CodeOption('99', 'Unknown'),
];
const _weather = [
  CodeOption('1', 'Clear'), CodeOption('2', 'Mist / Fog'), CodeOption('3', 'Rain'), CodeOption('4', 'Overcast'),
  CodeOption('5', 'Sleet / Hail'), CodeOption('6', 'Snow'), CodeOption('7', 'Dust'), CodeOption('8', 'Smog / Smoke'),
  CodeOption('99', 'Unknown'), CodeOption('98', 'Other'),
];
const _obstruction = [
  CodeOption('1', 'Crash site'), CodeOption('2', 'Roadworks'), CodeOption('3', 'Roadblock'), CodeOption('4', 'None'),
  CodeOption('98', 'Other'),
];
const _overtaking = [CodeOption('1', 'Barrier line'), CodeOption('2', 'Road sign'), CodeOption('3', 'None')];
const _trafficControl = [
  CodeOption('1', 'Traffic signal (TS)'), CodeOption('2', 'Stop sign'),
  CodeOption('3', 'Yield / Give Way sign or markings'), CodeOption('4', 'Officer'),
  CodeOption('5', 'Uncontrolled junction'), CodeOption('6', 'Boom'), CodeOption('7', 'Pedestrian crossing'),
  CodeOption('8', 'Barrier line'), CodeOption('9', 'Officer & traffic signal'),
  CodeOption('10', 'Not at junction, crossing or barrier line'), CodeOption('11', "All TS's out of order"),
  CodeOption('12', "Some TS's out of order"), CodeOption('13', "Flashing TS's"),
];
const _roadSigns = [
  CodeOption('1', 'Visible'), CodeOption('2', 'Not visible'), CodeOption('3', 'Damaged'),
  CodeOption('4', 'Road signs missing'), CodeOption('88', 'N/A'), CodeOption('98', 'Other'),
];
const _markings = [
  CodeOption('1', 'Good'), CodeOption('2', 'Visible'), CodeOption('3', 'Not visible'), CodeOption('88', 'Not applicable'),
];
const _crashType = [
  CodeOption('1', 'Head / rear end'), CodeOption('2', 'Head on'), CodeOption('3', 'Sideswipe: opposite directions'),
  CodeOption('4', 'Sideswipe: same direction'), CodeOption('5', 'Approach at angle, both straight'),
  CodeOption('6', 'Overturned'), CodeOption('7', 'Single vehicle left road'), CodeOption('8', 'With pedestrian'),
  CodeOption('9', 'With bicyclist'), CodeOption('10', 'With train'), CodeOption('11', 'With fixed object'),
  CodeOption('12', 'With animal'),
];
const _functional = [
  CodeOption('1', 'Freeway / Motorway'), CodeOption('2', 'On/Off ramp'), CodeOption('3', 'Dual carriageway'),
  CodeOption('4', 'Single carriageway (no median)'), CodeOption('5', 'On-road parking / rank'),
  CodeOption('6', 'Urban 1-way'), CodeOption('7', 'Urban 2-way'), CodeOption('8', 'Outside built-up area'),
  CodeOption('9', 'Restricted road'), CodeOption('10', 'Off-road parking / rank'), CodeOption('98', 'Other'),
  CodeOption('99', 'Unknown'),
];
const _junction = [
  CodeOption('1', 'Cross roads'), CodeOption('2', 'T-Junction'), CodeOption('3', 'Staggered junction'),
  CodeOption('4', 'Y-junction'), CodeOption('5', 'Circle'), CodeOption('6', 'Level crossing'),
  CodeOption('7', 'Not a junction or crossing'), CodeOption('8', 'On ramp / slipway'),
  CodeOption('9', 'Off-ramp / slipway'), CodeOption('10', 'Pedestrian crossing'),
  CodeOption('11', 'Property driveway / access'), CodeOption('98', 'Other'),
];
const _layout = [CodeOption('1', 'Straight'), CodeOption('2', 'Slight bend'), CodeOption('3', 'Sharp bend')];
const _surfaceType = [
  CodeOption('1', 'Tarmac'), CodeOption('2', 'Concrete'), CodeOption('3', 'Gravel / Dirt'), CodeOption('4', 'Block pave'),
  CodeOption('98', 'Other'),
];
const _surfaceQuality = [
  CodeOption('1', 'Good'), CodeOption('2', 'Bumpy'), CodeOption('3', 'Pothole/s'), CodeOption('4', 'Cracks'),
  CodeOption('5', 'Corrugated'), CodeOption('98', 'Other'),
];
const _surfaceCondition = [
  CodeOption('1', 'Dry'), CodeOption('2', 'Wet'), CodeOption('3', 'Damp'), CodeOption('4', 'Ice'), CodeOption('5', 'Snow'),
  CodeOption('6', 'Frost'), CodeOption('7', 'Slippery'), CodeOption('8', 'Flooding'), CodeOption('9', 'Loose gravel'),
];

/// Option fields whose printed choice carries a "Specify" box.
const _specify = {
  'obstructionCode': (['98'], 'obstructionOther'),
  'trafficControlTypeCode': (['12'], 'trafficControlSpecify'),
  'roadSignsConditionCode': (['98'], 'roadSignsOther'),
  'crashTypeCode': (['11', '12'], 'crashTypeSpecify'),
  'roadFunctionalClassCode': (['98'], 'roadFunctionalOther'),
};

/// Section D · environment (CR1 page 2). Same defaults and payload as the web.
class SectionDEnvironment extends ConsumerStatefulWidget {
  const SectionDEnvironment({super.key, required this.report, required this.readOnly, required this.onSaved});
  final ReportDetail report;
  final bool readOnly;
  final VoidCallback onSaved;

  @override
  ConsumerState<SectionDEnvironment> createState() => _SectionDEnvironmentState();
}

class _SectionDEnvironmentState extends ConsumerState<SectionDEnvironment> {
  late final Map<String, String> c; // codes + specify texts
  late final Set<String> _weatherCodes;
  late bool? _hitAndRun;
  bool _saving = false;

  @override
  void initState() {
    super.initState();
    final env = widget.report.map('environment');
    String v(String k, String def) => env[k] == null ? def : s(env[k]);
    c = {
      'lightConditionCode': v('lightConditionCode', '1'),
      'obstructionCode': v('obstructionCode', '4'),
      'obstructionOther': v('obstructionOther', ''),
      'overtakingControlCode': v('overtakingControlCode', '3'),
      'trafficControlTypeCode': v('trafficControlTypeCode', '1'),
      'trafficControlSpecify': v('trafficControlSpecify', ''),
      'roadSignsConditionCode': v('roadSignsConditionCode', '1'),
      'roadSignsOther': v('roadSignsOther', ''),
      'roadMarkingVisibilityCode': v('roadMarkingVisibilityCode', '1'),
      'crashTypeCode': v('crashTypeCode', '1'),
      'crashTypeSpecify': v('crashTypeSpecify', ''),
      'roadFunctionalClassCode': v('roadFunctionalClassCode', '7'),
      'roadFunctionalOther': v('roadFunctionalOther', ''),
      'junctionTypeCode': v('junctionTypeCode', '1'),
      'roadLayoutCode': v('roadLayoutCode', '1'),
      'roadSurfaceTypeCode': v('roadSurfaceTypeCode', '1'),
      'roadSurfaceQualityCode': v('roadSurfaceQualityCode', '1'),
      'roadSurfaceConditionCode': v('roadSurfaceConditionCode', '1'),
      'briefDescription': v('briefDescription', ''),
      'weatherOther': v('weatherOther', ''),
    };
    final w = (env['weatherConditions'] as List?) ?? const [];
    _weatherCodes = w.isEmpty ? {'1'} : {for (final x in w) s((x as Map)['weatherCode'])};
    _hitAndRun = env['isHitAndRun'] as bool?;
  }

  void _pick(String key, String? code) {
    setState(() {
      c[key] = code ?? '';
      final spec = _specify[key];
      if (spec != null && !spec.$1.contains(code)) c[spec.$2] = '';
    });
  }

  Widget _group(String title, String key, List<CodeOption> options) {
    final spec = _specify[key];
    final showSpecify = spec != null && spec.$1.contains(c[key]);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        OptionGroup(label: title, options: options, value: c[key]!.isEmpty ? null : c[key], onChanged: (v) => _pick(key, v)),
        if (showSpecify) ...[
          const SizedBox(height: 10),
          LabeledField(
            fieldKey: spec.$2,
            label: 'Specify',
            value: c[spec.$2]!,
            onChanged: (v) => c[spec.$2] = v,
          ),
        ],
      ],
    );
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    String? code(String k) => orNull(c[k]!);
    final body = {
      'trafficControlTypeCode': code('trafficControlTypeCode'),
      'trafficControlSpecify': code('trafficControlSpecify'),
      'roadSignsConditionCode': code('roadSignsConditionCode'),
      'roadSignsOther': code('roadSignsOther'),
      'roadMarkingVisibilityCode': code('roadMarkingVisibilityCode'),
      'crashTypeCode': code('crashTypeCode'),
      'crashTypeSpecify': code('crashTypeSpecify'),
      'isHitAndRun': _hitAndRun ?? false,
      'roadFunctionalClassCode': code('roadFunctionalClassCode'),
      'roadFunctionalOther': code('roadFunctionalOther'),
      'junctionTypeCode': code('junctionTypeCode'),
      'roadLayoutCode': code('roadLayoutCode'),
      'roadSurfaceTypeCode': code('roadSurfaceTypeCode'),
      'roadSurfaceQualityCode': code('roadSurfaceQualityCode'),
      'roadSurfaceConditionCode': code('roadSurfaceConditionCode'),
      'lightConditionCode': code('lightConditionCode'),
      'obstructionCode': code('obstructionCode'),
      'obstructionOther': code('obstructionOther'),
      'overtakingControlCode': code('overtakingControlCode'),
      'briefDescription': orNull(c['briefDescription']!),
      'weatherCodes': _weatherCodes.toList(),
      'weatherOther': _weatherCodes.contains('98') ? code('weatherOther') : null,
    };
    try {
      await ref.read(captureRepositoryProvider)
          .queueSection(ref.read(syncProvider.notifier), widget.report.id, 'D', 'Environment', body);
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Section D saved')));
      widget.onSaved();
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable && !widget.readOnly;
    return SectionScaffold(
      letter: 'D',
      title: 'Environment',
      editable: editable,
      saving: _saving,
      onSave: _save,
      saveLabel: 'Save & continue to E',
      children: [
        FormCard(title: 'Conditions', children: [
          _group('Light', 'lightConditionCode', _light),
          MultiOptionGroup(
            label: 'Weather (tick all that apply)',
            options: _weather,
            values: _weatherCodes,
            onToggle: (code) => setState(() {
              if (!_weatherCodes.remove(code)) _weatherCodes.add(code);
              if (!_weatherCodes.contains('98')) c['weatherOther'] = '';
            }),
          ),
          if (_weatherCodes.contains('98'))
            LabeledField(fieldKey: 'weatherOther', label: 'Other weather', value: c['weatherOther']!, onChanged: (v) => c['weatherOther'] = v),
          _group('Obstruction', 'obstructionCode', _obstruction),
          _group('Overtaking control', 'overtakingControlCode', _overtaking),
        ]),
        FormCard(title: 'Control & crash type', children: [
          _group('Traffic control', 'trafficControlTypeCode', _trafficControl),
          _group('Road signs', 'roadSignsConditionCode', _roadSigns),
          _group('Road markings', 'roadMarkingVisibilityCode', _markings),
          _group('Crash type', 'crashTypeCode', _crashType),
          YesNo(label: 'Hit and run', value: _hitAndRun, onChanged: (v) => setState(() => _hitAndRun = v)),
        ]),
        FormCard(title: 'Road', children: [
          _group('Functional class', 'roadFunctionalClassCode', _functional),
          _group('Junction type', 'junctionTypeCode', _junction),
          _group('Layout', 'roadLayoutCode', _layout),
          _group('Surface type', 'roadSurfaceTypeCode', _surfaceType),
          _group('Surface quality', 'roadSurfaceQualityCode', _surfaceQuality),
          _group('Surface condition', 'roadSurfaceConditionCode', _surfaceCondition),
        ]),
        _SketchCard(report: widget.report, editable: editable),
        FormCard(title: 'Brief description', children: [
          LabeledField(
            fieldKey: 'briefDescription',
            label: 'What happened',
            hint: 'Describe the sequence of events',
            upper: false,
            maxLines: 6,
            value: c['briefDescription']!,
            onChanged: (v) => c['briefDescription'] = v,
          ),
        ]),
      ],
    );
  }
}


/// Preview of the accident sketch (queued copy first, else the server's latest) and a button to draw.
class _SketchCard extends ConsumerWidget {
  const _SketchCard({required this.report, required this.editable});
  final ReportDetail report;
  final bool editable;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final queued = ref
        .watch(syncProvider)
        .jobs
        .where((j) => j.reportId == report.id && j.payload['category'] == sketchCategory)
        .lastOrNull;
    final server = report.attachments.where((a) => a.isSketch).lastOrNull;

    // The saved PNG already carries its own north arrow, so only the label is laid over it.
    Widget? image;
    if (queued != null) {
      image = Image.file(File(queued.payload['filePath'] as String), fit: BoxFit.contain, cacheWidth: 900);
    } else if (server != null) {
      image = ref.watch(attachmentBytesProvider((reportId: report.id, attachmentId: server.id))).when(
            data: (b) => Image.memory(b, fit: BoxFit.contain, cacheWidth: 900),
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (_, _) => const Center(child: Icon(Icons.broken_image_outlined, color: CrColors.muted)),
          );
    }

    // Same box as CR1 page 2: white area, "ACCIDENT SKETCH:" top-left, north star top-right.
    final preview = Stack(
      fit: StackFit.expand,
      children: [
        const ColoredBox(color: Colors.white),
        if (image != null) Padding(padding: const EdgeInsets.all(2), child: image),
        CustomPaint(
          painter: SketchPainter(marks: const [], north: 0, showLabel: true, paper: false, showCompass: image == null),
        ),
        if (image == null)
          const Center(
            child: Text('Tap Draw sketch to start', style: TextStyle(color: CrColors.muted, fontWeight: FontWeight.w600)),
          ),
      ],
    );

    final has = queued != null || server != null;
    return FormCard(
      title: 'Accident sketch',
      trailing: queued != null
          ? const Text('Waiting to upload', style: TextStyle(fontSize: 12, color: CrColors.amberInk, fontWeight: FontWeight.w600))
          : null,
      children: [
        Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            AspectRatio(
              aspectRatio: sketchAspect,
              child: DecoratedBox(
                decoration: BoxDecoration(border: Border.all(color: const Color(0xFF8D9A82))),
                child: ClipRect(child: preview),
              ),
            ),
            Container(
              padding: const EdgeInsets.fromLTRB(8, 6, 8, 8),
              decoration: const BoxDecoration(
                border: Border(
                  left: BorderSide(color: Color(0xFF8D9A82)),
                  right: BorderSide(color: Color(0xFF8D9A82)),
                  bottom: BorderSide(color: Color(0xFF8D9A82)),
                ),
              ),
              child: const Text(
                'Show Direction North with arrow.\nShow direction, position and reference number of each vehicle, pedestrian, '
                'alleged point of impact, tyre marks, fixed point(s), and other object(s) involved. '
                'Measurements are optional. Add additional page if required.',
                textAlign: TextAlign.center,
                style: TextStyle(fontSize: 11, color: CrColors.label, height: 1.35),
              ),
            ),
          ],
        ),
        if (editable)
          OutlinedButton.icon(
            onPressed: () => Navigator.of(context).push(MaterialPageRoute<bool>(builder: (_) => SketchScreen(report: report))),
            icon: Icon(has ? Icons.edit_outlined : Icons.draw_outlined),
            label: Text(has ? 'Edit sketch' : 'Draw sketch'),
          ),
      ],
    );
  }
}
