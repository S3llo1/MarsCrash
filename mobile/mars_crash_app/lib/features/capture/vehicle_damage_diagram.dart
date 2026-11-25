import 'package:flutter/material.dart';
import '../../core/theme.dart';

/// The CR1 vehicle damage diagram (page 2): car seen from above, front on the left,
/// zones 1–10 around the outside, 11 bonnet, 12 roof, 13 boot. Tap a zone to mark it.
/// Coordinates are in the printed diagram's 360×202 space and scaled to fit.
class VehicleDamageDiagram extends StatelessWidget {
  const VehicleDamageDiagram({super.key, required this.selected, required this.onToggle, this.editable = true});
  final Set<String> selected;
  final ValueChanged<String> onToggle;
  final bool editable;

  static const _w = 360.0;
  static const _h = 202.0;

  /// zone -> (tap/highlight area, number position)
  static const zones = <String, (Rect, Offset)>{
    '1': (Rect.fromLTRB(60, 50, 120, 72), Offset(38, 34)),
    '2': (Rect.fromLTRB(120, 50, 180, 72), Offset(150, 26)),
    '3': (Rect.fromLTRB(180, 50, 240, 72), Offset(210, 26)),
    '4': (Rect.fromLTRB(240, 50, 300, 72), Offset(322, 34)),
    '5': (Rect.fromLTRB(286, 72, 300, 130), Offset(336, 101)),
    '6': (Rect.fromLTRB(240, 130, 300, 152), Offset(322, 168)),
    '7': (Rect.fromLTRB(180, 130, 240, 152), Offset(210, 176)),
    '8': (Rect.fromLTRB(120, 130, 180, 152), Offset(150, 176)),
    '9': (Rect.fromLTRB(60, 130, 120, 152), Offset(38, 168)),
    '10': (Rect.fromLTRB(60, 72, 74, 130), Offset(24, 101)),
    '11': (Rect.fromLTRB(74, 72, 116, 130), Offset(95, 101)),
    '12': (Rect.fromLTRB(134, 70, 228, 132), Offset(181, 101)),
    '13': (Rect.fromLTRB(246, 72, 286, 130), Offset(266, 101)),
  };

  @override
  Widget build(BuildContext context) {
    return AspectRatio(
      aspectRatio: _w / _h,
      child: LayoutBuilder(
        builder: (context, box) {
          final scale = box.maxWidth / _w;
          return GestureDetector(
            behavior: HitTestBehavior.opaque,
            onTapUp: editable
                ? (d) {
                    final z = _hit(d.localPosition / scale);
                    if (z != null) onToggle(z);
                  }
                : null,
            child: Semantics(
              label: 'Vehicle damage diagram. Marked zones: ${selected.isEmpty ? 'none' : (selected.toList()..sort()).join(', ')}',
              child: CustomPaint(size: box.biggest, painter: _CarPainter(Set.of(selected), scale)),
            ),
          );
        },
      ),
    );
  }

  /// Number bubbles win (they're the obvious target), then the areas; inner zones first.
  static String? _hit(Offset p) {
    for (final e in zones.entries) {
      if ((e.value.$2 - p).distance < 18) return e.key;
    }
    for (final key in const ['11', '12', '13', '10', '5', '1', '2', '3', '4', '6', '7', '8', '9']) {
      if (zones[key]!.$1.inflate(4).contains(p)) return key;
    }
    return null;
  }
}

class _CarPainter extends CustomPainter {
  _CarPainter(this.selected, this.scale);
  final Set<String> selected;
  final double scale;

  static const _body = Color(0xFF6B716D);
  static const _roof = Color(0xFF7D837F);
  static const _glass = Color(0xFFF3F5F2);
  static const _line = Color(0xFF2A2F2C);

  @override
  void paint(Canvas canvas, Size size) {
    canvas.scale(scale);

    // Dashed guide lines between the zones, like the printed diagram
    final dash = Paint()
      ..color = _line
      ..strokeWidth = 1.2;
    for (final x in const [74.0, 180.0, 286.0]) {
      _dashed(canvas, Offset(x, 18), Offset(x, 184), dash);
    }
    for (final y in const [72.0, 130.0]) {
      _dashed(canvas, Offset(16, y), Offset(60, y), dash);
      _dashed(canvas, Offset(300, y), Offset(344, y), dash);
    }

    // Highlight marked outer zones under the car outline
    final hi = Paint()..color = CrColors.warning.withValues(alpha: 0.55);
    for (final z in selected) {
      final rect = VehicleDamageDiagram.zones[z]?.$1;
      if (rect != null && !const ['11', '12', '13'].contains(z)) {
        canvas.drawRRect(RRect.fromRectAndRadius(rect, const Radius.circular(6)), hi);
      }
    }

    // Body
    final body = RRect.fromRectAndCorners(
      const Rect.fromLTRB(60, 50, 300, 152),
      topLeft: const Radius.circular(34),
      bottomLeft: const Radius.circular(34),
      topRight: const Radius.circular(22),
      bottomRight: const Radius.circular(22),
    );
    canvas.drawRRect(body, Paint()..color = _body.withValues(alpha: 0.92));
    canvas.drawRRect(body, Paint()
      ..color = _line
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1.6);

    // Windscreen, roof, rear window
    canvas.drawRRect(RRect.fromRectAndRadius(const Rect.fromLTRB(116, 62, 136, 140), const Radius.circular(10)), Paint()..color = _glass);
    canvas.drawRRect(RRect.fromRectAndRadius(const Rect.fromLTRB(134, 66, 230, 136), const Radius.circular(8)), Paint()..color = _roof);
    canvas.drawRRect(RRect.fromRectAndRadius(const Rect.fromLTRB(228, 64, 246, 138), const Radius.circular(8)), Paint()..color = _glass);

    // Marked inner zones tint the bonnet / roof / boot
    for (final z in const ['11', '12', '13']) {
      if (selected.contains(z)) {
        canvas.drawRRect(
          RRect.fromRectAndRadius(VehicleDamageDiagram.zones[z]!.$1.deflate(2), const Radius.circular(10)),
          Paint()..color = CrColors.warning.withValues(alpha: 0.7),
        );
      }
    }

    // Zone numbers: outside ones plain, inside ones in white circles (as printed)
    for (final e in VehicleDamageDiagram.zones.entries) {
      final on = selected.contains(e.key);
      final inner = const ['11', '12', '13'].contains(e.key);
      final c = e.value.$2;
      if (on) {
        canvas.drawCircle(c, 13, Paint()..color = CrColors.warning);
      } else if (inner) {
        canvas.drawCircle(c, 13, Paint()..color = Colors.white);
        canvas.drawCircle(c, 13, Paint()
          ..color = _line
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1.2);
      }
      final tp = TextPainter(
        text: TextSpan(
          text: e.key,
          style: TextStyle(fontSize: 15, fontWeight: FontWeight.w800, color: on ? Colors.white : _line),
        ),
        textDirection: TextDirection.ltr,
      )..layout();
      tp.paint(canvas, c - Offset(tp.width / 2, tp.height / 2));
    }
  }

  void _dashed(Canvas canvas, Offset a, Offset b, Paint p) {
    const dashLen = 5.0, gap = 4.0;
    final total = (b - a).distance;
    final dir = (b - a) / total;
    var d = 0.0;
    while (d < total) {
      final e = (d + dashLen).clamp(0, total).toDouble();
      canvas.drawLine(a + dir * d, a + dir * e, p);
      d += dashLen + gap;
    }
  }

  @override
  bool shouldRepaint(covariant _CarPainter old) => old.selected.length != selected.length || !old.selected.containsAll(selected) || old.scale != scale;
}
