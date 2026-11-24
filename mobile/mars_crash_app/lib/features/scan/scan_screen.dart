import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import '../../core/theme.dart';
import 'disc_info.dart';

enum ScanMode { disc, barcode }

/// disc: returns DiscInfo. barcode: returns the raw String (paper book barcode).
class ScanScreen extends StatefulWidget {
  const ScanScreen({super.key, required this.mode});
  final ScanMode mode;

  @override
  State<ScanScreen> createState() => _ScanScreenState();
}

class _ScanScreenState extends State<ScanScreen> {
  late final MobileScannerController _controller = MobileScannerController(
    detectionSpeed: DetectionSpeed.noDuplicates,
    formats: widget.mode == ScanMode.disc
        ? const [BarcodeFormat.pdf417]
        : const [BarcodeFormat.code128, BarcodeFormat.code39, BarcodeFormat.qrCode, BarcodeFormat.pdf417],
  );
  DiscInfo? _result;
  bool _torch = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _onDetect(BarcodeCapture capture) {
    if (_result != null) return;
    for (final code in capture.barcodes) {
      final raw = code.rawValue;
      if (raw == null || raw.isEmpty) continue;

      if (widget.mode == ScanMode.barcode) {
        _controller.stop();
        context.pop(raw);
        return;
      }
      final disc = DiscInfo.tryParse(raw);
      if (disc != null) {
        _controller.stop();
        setState(() => _result = disc);
        return;
      }
    }
  }

  void _scanAgain() {
    setState(() => _result = null);
    _controller.start();
  }

  @override
  Widget build(BuildContext context) {
    final isDisc = widget.mode == ScanMode.disc;
    return Scaffold(
      backgroundColor: CrColors.scanBg,
      body: Stack(
        children: [
          Positioned.fill(child: MobileScanner(controller: _controller, onDetect: _onDetect)),
          Positioned.fill(child: Container(color: Colors.black.withValues(alpha: 0.35))),
          SafeArea(
            child: Column(
              children: [
                Padding(
                  padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
                  child: Row(
                    children: [
                      _RoundButton(icon: Icons.close_rounded, label: 'Close scanner', onTap: () => context.pop()),
                      Expanded(
                        child: Text(
                          isDisc ? 'Scan licence disc' : 'Scan book barcode',
                          textAlign: TextAlign.center,
                          style: const TextStyle(color: Colors.white, fontSize: 16, fontWeight: FontWeight.w600),
                        ),
                      ),
                      _RoundButton(
                        icon: _torch ? Icons.flashlight_off_rounded : Icons.flashlight_on_rounded,
                        label: 'Torch',
                        onTap: () {
                          _controller.toggleTorch();
                          setState(() => _torch = !_torch);
                        },
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: 40),
                const _Viewfinder(),
                const SizedBox(height: 22),
                Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 60),
                  child: Text(
                    isDisc
                        ? "Hold the disc's barcode inside the frame. It reads automatically."
                        : 'Hold the barcode inside the frame. It reads automatically.',
                    textAlign: TextAlign.center,
                    style: const TextStyle(color: Color(0xFFC9D3C6), fontSize: 14, height: 1.45),
                  ),
                ),
              ],
            ),
          ),
          if (_result != null)
            Align(
              alignment: Alignment.bottomCenter,
              child: _DiscResultSheet(
                disc: _result!,
                onScanAgain: _scanAgain,
                onUse: () => context.pop(_result),
              ),
            ),
        ],
      ),
    );
  }
}

class _Viewfinder extends StatelessWidget {
  const _Viewfinder();

  @override
  Widget build(BuildContext context) {
    Widget corner(Alignment a) {
      const side = BorderSide(color: CrColors.scanGreen, width: 4);
      final top = a.y < 0, left = a.x < 0;
      return Align(
        alignment: a,
        child: Container(
          width: 44,
          height: 44,
          decoration: BoxDecoration(
            border: Border(
              top: top ? side : BorderSide.none,
              bottom: top ? BorderSide.none : side,
              left: left ? side : BorderSide.none,
              right: left ? BorderSide.none : side,
            ),
            borderRadius: BorderRadius.only(
              topLeft: top && left ? const Radius.circular(16) : Radius.zero,
              topRight: top && !left ? const Radius.circular(16) : Radius.zero,
              bottomLeft: !top && left ? const Radius.circular(16) : Radius.zero,
              bottomRight: !top && !left ? const Radius.circular(16) : Radius.zero,
            ),
          ),
        ),
      );
    }

    return SizedBox(
      width: 260,
      height: 260,
      child: Stack(
        children: [
          corner(Alignment.topLeft),
          corner(Alignment.topRight),
          corner(Alignment.bottomLeft),
          corner(Alignment.bottomRight),
          Center(
            child: Container(
              height: 2,
              margin: const EdgeInsets.symmetric(horizontal: 24),
              decoration: BoxDecoration(
                color: CrColors.scanGreen,
                boxShadow: [BoxShadow(color: CrColors.scanGreen.withValues(alpha: 0.8), blurRadius: 12)],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _RoundButton extends StatelessWidget {
  const _RoundButton({required this.icon, required this.label, required this.onTap});
  final IconData icon;
  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white.withValues(alpha: 0.12),
      shape: const CircleBorder(),
      child: IconButton(tooltip: label, onPressed: onTap, icon: Icon(icon, color: Colors.white)),
    );
  }
}

class _DiscResultSheet extends StatelessWidget {
  const _DiscResultSheet({required this.disc, required this.onScanAgain, required this.onUse});
  final DiscInfo disc;
  final VoidCallback onScanAgain;
  final VoidCallback onUse;

  @override
  Widget build(BuildContext context) {
    Widget field(String label, String value, {bool code = false}) => Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(label, style: const TextStyle(fontSize: 12, color: CrColors.muted)),
            const SizedBox(height: 2),
            Text(value.isEmpty ? '—' : value,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: code ? mono(size: 16) : const TextStyle(fontSize: 15, fontWeight: FontWeight.w600)),
          ],
        );

    return Container(
      width: double.infinity,
      padding: EdgeInsets.fromLTRB(20, 12, 20, 20 + MediaQuery.paddingOf(context).bottom),
      decoration: const BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.vertical(top: Radius.circular(28)),
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Center(
            child: Container(
              width: 40,
              height: 4,
              decoration: BoxDecoration(color: CrColors.stroke, borderRadius: BorderRadius.circular(2)),
            ),
          ),
          const SizedBox(height: 14),
          const Row(
            children: [
              CircleAvatar(
                radius: 20,
                backgroundColor: CrColors.accentSoft,
                child: Icon(Icons.check_rounded, color: CrColors.accent),
              ),
              SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('Disc read', style: TextStyle(fontSize: 17, fontWeight: FontWeight.w700)),
                    Text('Check the details before using them', style: TextStyle(fontSize: 13, color: CrColors.muted)),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),
          GridView.count(
            crossAxisCount: 2,
            shrinkWrap: true,
            physics: const NeverScrollableScrollPhysics(),
            childAspectRatio: 3.6,
            crossAxisSpacing: 14,
            mainAxisSpacing: 8,
            children: [
              field('Licence number', disc.licenceNumber, code: true),
              field('Disc expiry', disc.expiry),
              field('Make', disc.make),
              field('Model', disc.model),
              field('Colour', disc.colour),
              field('VIN', disc.vin, code: true),
            ],
          ),
          const SizedBox(height: 18),
          Row(
            children: [
              OutlinedButton(onPressed: onScanAgain, child: const Text('Scan again')),
              const SizedBox(width: 10),
              Expanded(child: FilledButton(onPressed: onUse, child: const Text('Use this vehicle'))),
            ],
          ),
        ],
      ),
    );
  }
}
