import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';
import 'dart:ui' as ui;
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/local_store.dart';
import '../../core/theme.dart';
import '../attachments/attachments_repository.dart';
import '../sync/sync_controller.dart';
import '../sync/sync_models.dart';
import 'capture_models.dart';

/// The CR1 "ACCIDENT SKETCH" box (page 2): white landscape area, north star top-right,
/// instructions underneath. Drawn in landscape for room; saved as a PNG attachment.
const sketchAspect = 1.6;
const sketchCategory = 'AccidentSketch';

enum _Tool { pen, redPen, vehicle, pedestrian, impact, move }

abstract class _Mark {}

class _Stroke extends _Mark {
  _Stroke(this.color, this.width);
  final Color color;
  final double width; // at a 400 px short side
  final List<Offset> points = []; // normalised 0..1
}

class _Stamp extends _Mark {
  _Stamp(this.kind, this.label, this.pos);
  final _Tool kind; // vehicle | pedestrian | impact
  final String label;
  Offset pos; // normalised 0..1
}

class SketchScreen extends ConsumerStatefulWidget {
  const SketchScreen({super.key, required this.report});
  final ReportDetail report;

  @override
  ConsumerState<SketchScreen> createState() => _SketchScreenState();
}

class _SketchScreenState extends ConsumerState<SketchScreen> {
  final _marks = <_Mark>[];
  _Tool _tool = _Tool.pen;
  String _vehicle = 'A';
  double _north = 0; // radians, 0 = up
  ui.Image? _background; // previous sketch, drawn underneath
  bool _saving = false;

  // gesture state
  _Stroke? _live;
  _Stamp? _dragging;
  bool _rotating = false;

  late final List<String> _letters = {
    for (final v in widget.report.list('vehicles')) (v['vehicleLetter'] ?? '').toString().toUpperCase(),
  }.where((l) => l.isNotEmpty).toList()
    ..sort();

  @override
  void initState() {
    super.initState();
    SystemChrome.setPreferredOrientations([DeviceOrientation.landscapeLeft, DeviceOrientation.landscapeRight]);
    if (_letters.isNotEmpty) _vehicle = _letters.first;
    _loadPrevious();
  }

  @override
  void dispose() {
    SystemChrome.setPreferredOrientations(DeviceOrientation.values);
    super.dispose();
  }

  /// Start from the newest sketch: one still waiting to upload, else the server's latest.
  Future<void> _loadPrevious() async {
    try {
      final queued = ref
          .read(syncProvider)
          .jobs
          .where((j) => j.reportId == widget.report.id && j.payload['category'] == sketchCategory)
          .lastOrNull;
      List<int>? bytes;
      if (queued != null) {
        bytes = await File(queued.payload['filePath'] as String).readAsBytes();
      } else {
        final att = widget.report.attachments.where((a) => a.isSketch).lastOrNull;
        if (att != null) {
          bytes = await ref.read(attachmentBytesProvider((reportId: widget.report.id, attachmentId: att.id)).future);
        }
      }
      if (bytes == null) return;
      final codec = await ui.instantiateImageCodec(Uint8List.fromList(bytes));
      final frame = await codec.getNextFrame();
      if (mounted) setState(() => _background = frame.image);
    } catch (_) {
      // No previous sketch available offline: start blank.
    }
  }

  // ───────────── Gestures ─────────────

  Offset _norm(Offset local, Size size) =>
      Offset((local.dx / size.width).clamp(0, 1), (local.dy / size.height).clamp(0, 1));

  void _onStart(Offset local, Size size) {
    final compass = SketchPainter.compassCentre(size);
    if ((local - compass).distance < SketchPainter.compassRadius(size) * 1.4) {
      _rotating = true;
      _rotate(local, size);
      return;
    }
    final n = _norm(local, size);
    if (_tool == _Tool.move || _tool == _Tool.vehicle || _tool == _Tool.pedestrian || _tool == _Tool.impact) {
      final hit = _marks.whereType<_Stamp>().lastWhere(
            (s) => (Offset(s.pos.dx * size.width, s.pos.dy * size.height) - local).distance < 28,
            orElse: () => _Stamp(_Tool.move, '', Offset.zero),
          );
      if (hit.label.isNotEmpty || hit.kind == _Tool.impact) {
        _dragging = hit;
        return;
      }
    }
    switch (_tool) {
      case _Tool.pen:
      case _Tool.redPen:
        _live = _Stroke(_tool == _Tool.redPen ? CrColors.danger : const Color(0xFF111111), _tool == _Tool.redPen ? 2.2 : 2.6)
          ..points.add(n);
        setState(() => _marks.add(_live!));
      case _Tool.vehicle:
        setState(() => _marks.add(_Stamp(_Tool.vehicle, _vehicle, n)));
      case _Tool.pedestrian:
        final count = _marks.whereType<_Stamp>().where((s) => s.kind == _Tool.pedestrian).length;
        setState(() => _marks.add(_Stamp(_Tool.pedestrian, String.fromCharCode('P'.codeUnitAt(0) + count), n)));
      case _Tool.impact:
        setState(() => _marks.add(_Stamp(_Tool.impact, 'X', n)));
      case _Tool.move:
        break;
    }
  }

  void _onUpdate(Offset local, Size size) {
    if (_rotating) return _rotate(local, size);
    if (_dragging != null) return setState(() => _dragging!.pos = _norm(local, size));
    if (_live != null) setState(() => _live!.points.add(_norm(local, size)));
  }

  void _onEnd() {
    _live = null;
    _dragging = null;
    _rotating = false;
  }

  void _rotate(Offset local, Size size) {
    final c = SketchPainter.compassCentre(size);
    final v = local - c;
    setState(() => _north = math.atan2(v.dx, -v.dy));
  }

  // ───────────── Save ─────────────

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      const out = Size(1600, 1000);
      final rec = ui.PictureRecorder();
      SketchPainter(marks: _marks, north: _north, background: _background).paint(Canvas(rec), out);
      final image = await rec.endRecording().toImage(out.width.toInt(), out.height.toInt());
      final png = (await image.toByteData(format: ui.ImageByteFormat.png))!.buffer.asUint8List();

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
              'fileName': 'accident-sketch.png',
              'category': sketchCategory,
              'label': 'Scene sketch',
            },
          ));
      if (mounted) Navigator.pop(context, true);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _clear() async {
    final yes = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Clear the sketch?'),
        content: const Text('Everything drawn, including the earlier sketch, is removed.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Keep')),
          TextButton(
            style: TextButton.styleFrom(foregroundColor: CrColors.danger),
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Clear'),
          ),
        ],
      ),
    );
    if (yes == true) {
      setState(() {
        _marks.clear();
        _background = null;
        _north = 0;
      });
    }
  }

  // ───────────── UI ─────────────

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable;
    return Scaffold(
      backgroundColor: CrColors.surface,
      body: SafeArea(
        child: Row(
          children: [
            // Tool rail
            if (editable)
              Container(
                width: 76,
                margin: const EdgeInsets.fromLTRB(10, 10, 0, 10),
                decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(22)),
                child: SingleChildScrollView(
                  padding: const EdgeInsets.symmetric(vertical: 8),
                  child: Column(
                    children: [
                      _ToolButton(icon: Icons.edit_rounded, label: 'Pen', selected: _tool == _Tool.pen, onTap: () => setState(() => _tool = _Tool.pen)),
                      _ToolButton(
                        icon: Icons.edit_rounded,
                        label: 'Red',
                        color: CrColors.danger,
                        selected: _tool == _Tool.redPen,
                        onTap: () => setState(() => _tool = _Tool.redPen),
                      ),
                      _ToolButton(
                        icon: Icons.directions_car_rounded,
                        label: 'Vehicle $_vehicle',
                        selected: _tool == _Tool.vehicle,
                        onTap: () => setState(() {
                          // Tap again to cycle A → B → C
                          if (_tool == _Tool.vehicle && _letters.length > 1) {
                            _vehicle = _letters[(_letters.indexOf(_vehicle) + 1) % _letters.length];
                          }
                          _tool = _Tool.vehicle;
                        }),
                      ),
                      _ToolButton(
                        icon: Icons.directions_walk_rounded,
                        label: 'Person',
                        selected: _tool == _Tool.pedestrian,
                        onTap: () => setState(() => _tool = _Tool.pedestrian),
                      ),
                      _ToolButton(
                        icon: Icons.close_rounded,
                        label: 'Impact',
                        color: CrColors.danger,
                        selected: _tool == _Tool.impact,
                        onTap: () => setState(() => _tool = _Tool.impact),
                      ),
                      _ToolButton(
                        icon: Icons.open_with_rounded,
                        label: 'Move',
                        selected: _tool == _Tool.move,
                        onTap: () => setState(() => _tool = _Tool.move),
                      ),
                      const Divider(indent: 14, endIndent: 14),
                      _ToolButton(
                        icon: Icons.undo_rounded,
                        label: 'Undo',
                        onTap: _marks.isEmpty ? null : () => setState(() => _marks.removeLast()),
                      ),
                      _ToolButton(icon: Icons.delete_sweep_outlined, label: 'Clear', onTap: _clear),
                    ],
                  ),
                ),
              ),
            // Paper
            Expanded(
              child: Padding(
                padding: const EdgeInsets.all(10),
                child: Column(
                  children: [
                    Row(
                      children: [
                        IconButton(
                          tooltip: 'Close',
                          onPressed: () => Navigator.pop(context, false),
                          icon: const Icon(Icons.close_rounded),
                        ),
                        Expanded(
                          child: Text(
                            'Accident sketch · ${widget.report.displayId}',
                            style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700),
                          ),
                        ),
                        const Text('Drag the star to point North', style: TextStyle(fontSize: 12, color: CrColors.muted)),
                        const SizedBox(width: 12),
                        if (editable)
                          FilledButton(
                            style: FilledButton.styleFrom(minimumSize: const Size(0, 40), padding: const EdgeInsets.symmetric(horizontal: 20)),
                            onPressed: _saving ? null : _save,
                            child: _saving
                                ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                                : const Text('Save sketch'),
                          ),
                      ],
                    ),
                    const SizedBox(height: 6),
                    Expanded(
                      child: Center(
                        child: AspectRatio(
                          aspectRatio: sketchAspect,
                          child: Container(
                            decoration: BoxDecoration(
                              border: Border.all(color: const Color(0xFF8D9A82)),
                              boxShadow: [BoxShadow(color: Colors.black.withValues(alpha: 0.06), blurRadius: 12)],
                            ),
                            child: LayoutBuilder(
                              builder: (context, box) {
                                final size = box.biggest;
                                return GestureDetector(
                                  onPanStart: editable ? (d) => _onStart(d.localPosition, size) : null,
                                  onPanUpdate: editable ? (d) => _onUpdate(d.localPosition, size) : null,
                                  onPanEnd: editable ? (_) => _onEnd() : null,
                                  onTapUp: editable
                                      ? (d) {
                                          _onStart(d.localPosition, size);
                                          _onEnd();
                                        }
                                      : null,
                                  child: CustomPaint(
                                    size: size,
                                    painter: SketchPainter(
                                      marks: _marks,
                                      north: _north,
                                      background: _background,
                                      showLabel: true,
                                      repaintToken: _marks.length + (_live?.points.length ?? 0),
                                    ),
                                  ),
                                );
                              },
                            ),
                          ),
                        ),
                      ),
                    ),
                    const SizedBox(height: 6),
                    const Text(
                      'Show North with the arrow. Show direction, position and reference of each vehicle, pedestrian, '
                      'point of impact, tyre marks, fixed points and other objects. Measurements are optional.',
                      textAlign: TextAlign.center,
                      style: TextStyle(fontSize: 11, color: CrColors.label, height: 1.35),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _ToolButton extends StatelessWidget {
  const _ToolButton({required this.icon, required this.label, required this.onTap, this.selected = false, this.color});
  final IconData icon;
  final String label;
  final VoidCallback? onTap;
  final bool selected;
  final Color? color;

  @override
  Widget build(BuildContext context) {
    final fg = onTap == null ? CrColors.stroke : (color ?? (selected ? CrColors.accent : CrColors.label));
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      child: Material(
        color: selected ? CrColors.accentSoft : Colors.transparent,
        borderRadius: BorderRadius.circular(14),
        child: InkWell(
          borderRadius: BorderRadius.circular(14),
          onTap: onTap,
          child: SizedBox(
            width: 60,
            height: 54,
            child: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                Icon(icon, color: fg, size: 22),
                const SizedBox(height: 2),
                Text(label,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: TextStyle(fontSize: 10, fontWeight: selected ? FontWeight.w700 : FontWeight.w500, color: fg)),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

/// Paints the sketch box. Used on screen and, at 1600×1000, for the saved PNG.
class SketchPainter extends CustomPainter {
  SketchPainter({
    required this.marks,
    required this.north,
    this.background,
    this.showLabel = false,
    this.paper = true,
    this.showCompass = true,
    this.repaintToken = 0,
  });

  final List<_Mark> marks;
  final double north;
  final ui.Image? background;
  final bool showLabel; // "ACCIDENT SKETCH:" like the paper; the PDF already prints it, so not exported
  final bool paper; // white background (off when layered over an image)
  final bool showCompass;
  final int repaintToken;

  static Offset compassCentre(Size s) => Offset(s.width - compassRadius(s) - s.shortestSide * 0.05, compassRadius(s) + s.shortestSide * 0.05);
  static double compassRadius(Size s) => s.shortestSide * 0.09;

  @override
  void paint(Canvas canvas, Size size) {
    final unit = size.shortestSide / 400; // scale strokes/text to the canvas
    if (paper) canvas.drawRect(Offset.zero & size, Paint()..color = Colors.white);

    if (background != null) {
      paintImage(canvas: canvas, rect: Offset.zero & size, image: background!, fit: BoxFit.contain);
    }

    if (showLabel) {
      _text(canvas, 'ACCIDENT SKETCH:', Offset(8 * unit, 6 * unit), 9 * unit, FontWeight.w800, const Color(0xFF222222));
    }

    Offset p(Offset n) => Offset(n.dx * size.width, n.dy * size.height);

    for (final m in marks) {
      if (m is _Stroke && m.points.isNotEmpty) {
        final paint = Paint()
          ..color = m.color
          ..strokeWidth = m.width * unit
          ..style = PaintingStyle.stroke
          ..strokeCap = StrokeCap.round
          ..strokeJoin = StrokeJoin.round;
        if (m.points.length == 1) {
          canvas.drawCircle(p(m.points.first), m.width * unit / 2, paint..style = PaintingStyle.fill);
          continue;
        }
        final path = Path()..moveTo(p(m.points.first).dx, p(m.points.first).dy);
        for (final pt in m.points.skip(1)) {
          final o = p(pt);
          path.lineTo(o.dx, o.dy);
        }
        canvas.drawPath(path, paint);
      } else if (m is _Stamp) {
        _stamp(canvas, m, p(m.pos), unit);
      }
    }

    if (showCompass) _compass(canvas, compassCentre(size), compassRadius(size), unit);
  }

  void _stamp(Canvas canvas, _Stamp s, Offset c, double unit) {
    switch (s.kind) {
      case _Tool.vehicle:
        final r = RRect.fromRectAndRadius(Rect.fromCenter(center: c, width: 34 * unit, height: 18 * unit), Radius.circular(4 * unit));
        canvas.drawRRect(r, Paint()..color = Colors.white);
        canvas.drawRRect(r, Paint()
          ..color = const Color(0xFF111111)
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1.6 * unit);
        _text(canvas, s.label, c, 11 * unit, FontWeight.w800, const Color(0xFF111111), centre: true);
      case _Tool.pedestrian:
        canvas.drawCircle(c, 10 * unit, Paint()..color = Colors.white);
        canvas.drawCircle(c, 10 * unit, Paint()
          ..color = const Color(0xFF111111)
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1.6 * unit);
        _text(canvas, s.label, c, 10 * unit, FontWeight.w800, const Color(0xFF111111), centre: true);
      default: // impact
        final paint = Paint()
          ..color = CrColors.danger
          ..strokeWidth = 2.6 * unit
          ..strokeCap = StrokeCap.round;
        final d = 7 * unit;
        canvas.drawLine(c + Offset(-d, -d), c + Offset(d, d), paint);
        canvas.drawLine(c + Offset(-d, d), c + Offset(d, -d), paint);
    }
  }

  /// 8-point star like the printed one, with the north ray drawn as an arrow and labelled N.
  void _compass(Canvas canvas, Offset c, double r, double unit) {
    final thin = Paint()
      ..color = const Color(0xFF333333)
      ..strokeWidth = 1.1 * unit
      ..strokeCap = StrokeCap.round;
    for (var i = 0; i < 8; i++) {
      final a = north + i * math.pi / 4;
      final len = i.isEven ? r : r * 0.6;
      final tip = c + Offset(math.sin(a) * len, -math.cos(a) * len);
      canvas.drawLine(c, tip, thin);
      if (i.isEven && i != 0) {
        // slim diamond on the main rays, like the printed star
        final side = Offset(math.cos(a), math.sin(a)) * (2.2 * unit);
        final mid = c + Offset(math.sin(a) * len * 0.45, -math.cos(a) * len * 0.45);
        canvas.drawPath(
          Path()
            ..moveTo(c.dx, c.dy)
            ..lineTo(mid.dx + side.dx, mid.dy + side.dy)
            ..lineTo(tip.dx, tip.dy)
            ..lineTo(mid.dx - side.dx, mid.dy - side.dy)
            ..close(),
          Paint()..color = const Color(0xFF555555),
        );
      }
    }
    // North arrow
    final a = north;
    final tip = c + Offset(math.sin(a) * r * 1.05, -math.cos(a) * r * 1.05);
    final side = Offset(math.cos(a), math.sin(a)) * (4 * unit);
    final base = c + Offset(math.sin(a) * r * 0.35, -math.cos(a) * r * 0.35);
    canvas.drawPath(
      Path()
        ..moveTo(tip.dx, tip.dy)
        ..lineTo(base.dx + side.dx, base.dy + side.dy)
        ..lineTo(base.dx - side.dx, base.dy - side.dy)
        ..close(),
      Paint()..color = const Color(0xFF111111),
    );
    final labelPos = c + Offset(math.sin(a) * (r + 9 * unit), -math.cos(a) * (r + 9 * unit));
    _text(canvas, 'N', labelPos, 10 * unit, FontWeight.w800, const Color(0xFF111111), centre: true);
  }

  void _text(Canvas canvas, String t, Offset at, double size, FontWeight w, Color color, {bool centre = false}) {
    final tp = TextPainter(
      text: TextSpan(text: t, style: TextStyle(fontSize: size, fontWeight: w, color: color, letterSpacing: 0.3)),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, centre ? at - Offset(tp.width / 2, tp.height / 2) : at);
  }

  @override
  bool shouldRepaint(covariant SketchPainter old) => true;
}
