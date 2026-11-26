import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:latlong2/latlong.dart';
import '../../core/config.dart';
import '../../core/theme.dart';

/// Plots one crash location. When [onPick] is set the officer can tap the map to place or move the pin
/// (e.g. when GPS is poor or the report is captured away from the scene).
///
/// When the location changes from outside (GPS button, typed co-ordinates) the map is rebuilt centred on it:
/// moving an already-drawn map through its controller left the tiles grey. A tap on the map only moves the pin,
/// so the map never jumps under the officer's finger.
/// A place plotted next to the crash pin, e.g. a SAPS station or metro police office.
class MapPlace {
  const MapPlace({required this.point, required this.label, this.secondary = false});
  final LatLng point;
  final String label;
  final bool secondary; // metro police / traffic (amber) rather than SAPS (green)
}

class LocationMap extends StatefulWidget {
  const LocationMap({super.key, required this.point, this.onPick, this.places = const [], this.height = 220});

  /// Current pin; null shows South Africa with a hint to tap.
  final LatLng? point;
  final ValueChanged<LatLng>? onPick;

  /// Nearby stations to plot (tap a marker for its name).
  final List<MapPlace> places;
  final double height;

  @override
  State<LocationMap> createState() => _LocationMapState();
}

class _LocationMapState extends State<LocationMap> {
  int _generation = 0;     // bumps to rebuild the map on a new centre
  LatLng? _picked;         // last point placed by tapping this map
  LatLng? _centre;         // centre the current map was built with

  @override
  void initState() {
    super.initState();
    _centre = widget.point;
  }

  @override
  void didUpdateWidget(LocationMap old) {
    super.didUpdateWidget(old);
    final p = widget.point;
    if (p != null && p != old.point && p != _picked) _recentre(p);
  }

  void _recentre(LatLng p) => setState(() {
        _centre = p;
        _generation++;
      });

  @override
  Widget build(BuildContext context) {
    final p = widget.point;
    final editable = widget.onPick != null;
    final centre = _centre;

    return ClipRRect(
      borderRadius: BorderRadius.circular(14),
      child: SizedBox(
        height: widget.height,
        width: double.infinity,
        child: Stack(
          children: [
            FlutterMap(
              key: ValueKey(_generation),
              options: MapOptions(
                initialCenter: centre ?? const LatLng(MapConfig.fallbackLat, MapConfig.fallbackLng),
                initialZoom: centre != null ? MapConfig.pinZoom : MapConfig.fallbackZoom,
                maxZoom: MapConfig.maxZoom,
                interactionOptions: const InteractionOptions(flags: InteractiveFlag.all & ~InteractiveFlag.rotate),
                onTap: editable
                    ? (_, latLng) {
                        _picked = latLng;
                        widget.onPick!(latLng);
                      }
                    : null,
              ),
              children: [
                TileLayer(
                  urlTemplate: MapConfig.tileUrl,
                  userAgentPackageName: MapConfig.userAgent,
                  maxZoom: MapConfig.maxZoom,
                ),
                if (widget.places.isNotEmpty)
                  MarkerLayer(markers: [
                    for (final place in widget.places)
                      Marker(
                        point: place.point,
                        width: 30,
                        height: 30,
                        child: Tooltip(
                          message: place.label,
                          triggerMode: TooltipTriggerMode.tap,
                          child: Container(
                            decoration: BoxDecoration(
                              color: place.secondary ? CrColors.amberSoft : CrColors.accentSoft,
                              shape: BoxShape.circle,
                              border: Border.all(color: place.secondary ? CrColors.warning : CrColors.accent, width: 2),
                            ),
                            child: Icon(Icons.local_police_outlined, size: 16, color: place.secondary ? CrColors.amberInk : CrColors.accent),
                          ),
                        ),
                      ),
                  ]),
                if (p != null)
                  MarkerLayer(markers: [
                    Marker(
                      point: p,
                      width: 44,
                      height: 44,
                      alignment: Alignment.topCenter,
                      child: const Icon(Icons.location_on_rounded, size: 44, color: CrColors.danger),
                    ),
                  ]),
                RichAttributionWidget(
                  alignment: AttributionAlignment.bottomRight,
                  attributions: [TextSourceAttribution(MapConfig.attribution)],
                ),
              ],
            ),
            if (editable)
              Positioned(
                left: 8,
                top: 8,
                child: IgnorePointer(
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                    decoration: BoxDecoration(
                      color: Colors.white.withValues(alpha: 0.92),
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(color: CrColors.stroke),
                    ),
                    child: Row(mainAxisSize: MainAxisSize.min, children: [
                      const Icon(Icons.touch_app_outlined, size: 14, color: CrColors.label),
                      const SizedBox(width: 6),
                      Text(p == null ? 'Tap the map to place the crash' : 'Tap to move the pin',
                          style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: CrColors.label)),
                    ]),
                  ),
                ),
              ),
            if (p != null)
              Positioned(
                right: 8,
                top: 8,
                child: Material(
                  color: Colors.white,
                  shape: const CircleBorder(side: BorderSide(color: CrColors.stroke)),
                  child: IconButton(
                    tooltip: 'Centre on the pin',
                    visualDensity: VisualDensity.compact,
                    icon: const Icon(Icons.center_focus_strong_outlined, size: 20, color: CrColors.accent),
                    onPressed: () => _recentre(p),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
