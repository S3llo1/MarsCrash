import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../jurisdictions/jurisdiction_repository.dart';
import '../scan/disc_info.dart';
import '../sync/sync_controller.dart';
import 'reports_repository.dart';

class NewReportScreen extends ConsumerStatefulWidget {
  const NewReportScreen({super.key, this.initialDisc});
  final DiscInfo? initialDisc; // carried through to Vehicle A when started from "Scan disc"

  @override
  ConsumerState<NewReportScreen> createState() => _NewReportScreenState();
}

class _NewReportScreenState extends ConsumerState<NewReportScreen> {
  final _bookCtrl = TextEditingController();

  Position? _position;
  String? _locationError;
  bool _locating = true;

  List<Office> _nearest = const [];
  JurisdictionMatch? _match; // CR1 Rule 6 suggestion from GPS
  Office? _selected;
  bool _showAllStations = false;

  // Manual fallback
  bool _manual = false;
  List<Province> _provinces = const [];
  List<District> _districts = const [];
  List<Office> _offices = const [];
  Province? _province;
  District? _district;

  bool _creating = false;
  String? _error;

  JurisdictionRepository get _repo => ref.read(jurisdictionRepositoryProvider);

  @override
  void initState() {
    super.initState();
    _locate();
  }

  @override
  void dispose() {
    _bookCtrl.dispose();
    super.dispose();
  }

  Future<void> _locate() async {
    setState(() {
      _locating = true;
      _locationError = null;
    });
    try {
      if (!await Geolocator.isLocationServiceEnabled()) throw 'Location is turned off on this device.';
      var permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) permission = await Geolocator.requestPermission();
      if (permission == LocationPermission.denied || permission == LocationPermission.deniedForever) {
        throw 'Location permission was not granted.';
      }
      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.high, timeLimit: Duration(seconds: 20)),
      );
      final match = await _repo.match(pos.latitude, pos.longitude);
      // By district, not distance: the crash point's district decides which stations are offered.
      var offices = <Office>[];
      final districtId = match.isConfident ? match.station!.districtId : null;
      if (districtId != null) {
        List<Office> all;
        try {
          all = await _repo.directory();
        } catch (_) {
          all = await _repo.offices(districtId);
        }
        offices = officesInDistrict(all, districtId, lat: pos.latitude, lng: pos.longitude);
        // The suggested station leads (a precinct match may not be the closest one).
        final suggested = offices.where((o) => o.id == match.station!.id).firstOrNull ?? match.station!;
        offices = [suggested, ...offices.where((o) => o.id != suggested.id)];
      }
      if (!mounted) return;
      setState(() {
        _position = pos;
        _match = match;
        _nearest = offices;
        _selected = offices.isNotEmpty ? offices.first : null;
      });
      if (offices.isEmpty) await _switchToManual(prefillFrom: match.station);
    } catch (e) {
      if (!mounted) return;
      setState(() => _locationError = e.toString());
      _switchToManual();
    } finally {
      if (mounted) setState(() => _locating = false);
    }
  }

  /// Opens the province / district / station lists, pre-filled with the crash point's district when known.
  Future<void> _switchToManual({Office? prefillFrom}) async {
    setState(() => _manual = true);
    try {
      if (_provinces.isEmpty) {
        final list = await _repo.provinces();
        if (!mounted) return;
        setState(() => _provinces = list);
      }
      final from = prefillFrom ?? (_match?.isConfident == true ? _match!.station : null);
      if (from?.provinceId == null || _province != null) return;
      final province = _provinces.where((p) => p.id == from!.provinceId).firstOrNull;
      if (province == null) return;
      await _pickProvince(province);
      final district = _districts.where((d) => d.id == from!.districtId).firstOrNull;
      if (district == null) return;
      await _pickDistrict(district);
      if (mounted && _selected == null) setState(() => _selected = _offices.where((o) => o.id == from!.id).firstOrNull);
    } catch (e) {
      if (mounted) setState(() => _error = e.toString());
    }
  }

  Future<void> _pickProvince(Province? p) async {
    setState(() {
      _province = p;
      _district = null;
      _districts = const [];
      _offices = const [];
      _selected = null;
    });
    if (p == null) return;
    final list = await _repo.districts(p.id);
    if (mounted) setState(() => _districts = list);
  }

  Future<void> _pickDistrict(District? d) async {
    setState(() {
      _district = d;
      _offices = const [];
      _selected = null;
    });
    if (d == null) return;
    final list = await _repo.offices(d.id);
    if (mounted) setState(() => _offices = list);
  }

  Future<void> _scanBook() async {
    final value = await context.push<String>('/scan?mode=barcode');
    if (value != null && mounted) setState(() => _bookCtrl.text = value.toUpperCase());
  }

  Future<void> _create() async {
    final provinceId = _manual ? _province?.id : _selected?.provinceId;
    final districtId = _manual ? _district?.id : _selected?.districtId;
    if (provinceId == null) {
      setState(() => _error = 'Choose where the crash happened first.');
      return;
    }

    setState(() {
      _creating = true;
      _error = null;
    });
    try {
      // Queued: the report exists on the phone at once and syncs on its own.
      final id = await ref.read(reportsRepositoryProvider).createQueued(
            ref.read(syncProvider.notifier),
            provinceId: provinceId,
            districtId: districtId,
            stationId: _selected?.id,
            suggestedStationId: _manual ? null : _match?.station?.id,
            paperBookBarcode: _bookCtrl.text,
          );
      if (mounted) context.pushReplacement('/reports/$id/capture', extra: widget.initialDisc);
    } catch (e) {
      if (mounted) setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _creating = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;

    return Scaffold(
      appBar: AppBar(
        leading: Padding(
          padding: const EdgeInsets.only(left: 12),
          child: IconButton.filledTonal(
            tooltip: 'Back',
            style: IconButton.styleFrom(backgroundColor: Colors.white),
            onPressed: () => context.pop(),
            icon: const Icon(Icons.arrow_back_ios_new_rounded, size: 18),
          ),
        ),
        title: const Text('New crash report', style: TextStyle(fontSize: 17, fontWeight: FontWeight.w700)),
        centerTitle: true,
      ),
      body: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
        children: [
          Text('Where did it happen?', style: text.headlineSmall?.copyWith(fontWeight: FontWeight.w700)),
          const SizedBox(height: 6),
          Text(
            _manual ? 'Choose the province, district and station.' : 'We use your location to suggest the station.',
            style: text.bodyMedium?.copyWith(color: CrColors.muted),
          ),
          const SizedBox(height: 18),
          if (widget.initialDisc != null) ...[
            _DiscBanner(disc: widget.initialDisc!),
            const SizedBox(height: 14),
          ],
          if (_error != null) ...[
            _InlineError(_error!),
            const SizedBox(height: 14),
          ],
          _LocationCard(
            locating: _locating,
            position: _position,
            error: _locationError,
            onRetry: _locate,
          ),
          const SizedBox(height: 22),
          if (!_manual) ...[
            Row(
              children: [
                const Expanded(child: Text('Occurred at station', style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700))),
                TextButton(onPressed: () => _switchToManual(), child: const Text('Choose manually')),
              ],
            ),
            const SizedBox(height: 4),
            if (_match?.station != null && !_locating) ...[
              _MatchNote(match: _match!, overridden: _selected?.id != _match!.station!.id),
              const SizedBox(height: 8),
            ],
            if (!_locating && _nearest.isNotEmpty && (_match?.station?.districtName ?? _nearest.first.districtName) != null) ...[
              Padding(
                padding: const EdgeInsets.only(left: 4, bottom: 6),
                child: Text('Stations in ${_match?.station?.districtName ?? _nearest.first.districtName}',
                    style: const TextStyle(fontSize: 12.5, fontWeight: FontWeight.w600, color: CrColors.label)),
              ),
            ],
            if (_locating)
              const _CardBox(child: Padding(padding: EdgeInsets.all(20), child: Center(child: CircularProgressIndicator())))
            else
              _CardBox(
                padding: const EdgeInsets.all(6),
                child: RadioGroup<Office>(
                  groupValue: _selected,
                  onChanged: (o) => setState(() => _selected = o),
                  child: Column(
                    children: [
                      for (final o in _nearest.take(_showAllStations ? _nearest.length : 4))
                        _StationTile(office: o, selected: _selected?.id == o.id, onTap: () => setState(() => _selected = o)),
                      if (!_showAllStations && _nearest.length > 4)
                        TextButton(
                          onPressed: () => setState(() => _showAllStations = true),
                          child: Text('Show all ${_nearest.length} offices in this district'),
                        ),
                    ],
                  ),
                ),
              ),
          ] else ...[
            const Text('Jurisdiction', style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
            const SizedBox(height: 10),
            DropdownButtonFormField<Province>(
              initialValue: _province,
              decoration: const InputDecoration(labelText: 'Province'),
              items: [for (final p in _provinces) DropdownMenuItem(value: p, child: Text(p.name))],
              onChanged: _pickProvince,
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<District>(
              key: ValueKey('d${_province?.id}'),
              initialValue: _district,
              decoration: const InputDecoration(labelText: 'District'),
              items: [for (final d in _districts) DropdownMenuItem(value: d, child: Text(d.name))],
              onChanged: _districts.isEmpty ? null : _pickDistrict,
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<Office>(
              key: ValueKey('o${_district?.id}'),
              initialValue: _selected,
              isExpanded: true,
              decoration: const InputDecoration(labelText: 'Station'),
              items: [for (final o in _offices) DropdownMenuItem(value: o, child: Text(o.name, overflow: TextOverflow.ellipsis))],
              onChanged: _offices.isEmpty ? null : (o) => setState(() => _selected = o),
            ),
          ],
          const SizedBox(height: 22),
          const Text('Paper book barcode (optional)',
              style: TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
          const SizedBox(height: 6),
          TextField(
            controller: _bookCtrl,
            textCapitalization: TextCapitalization.characters,
            style: mono(size: 16, weight: FontWeight.w600),
            decoration: InputDecoration(
              fillColor: Colors.white,
              hintText: 'e.g. GP1711947',
              suffixIcon: Padding(
                padding: const EdgeInsets.all(6),
                child: IconButton.filledTonal(
                  tooltip: 'Scan barcode',
                  style: IconButton.styleFrom(backgroundColor: CrColors.accentSoft, foregroundColor: CrColors.accent),
                  onPressed: _scanBook,
                  icon: const Icon(Icons.qr_code_scanner_rounded, size: 20),
                ),
              ),
            ),
          ),
        ],
      ),
      bottomNavigationBar: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 12),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              FilledButton(
                onPressed: _creating || _locating ? null : _create,
                child: _creating
                    ? const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2.4, color: Colors.white))
                    : const Text('Create report'),
              ),
              const SizedBox(height: 8),
              const Text('Works offline · the MARS ID arrives once it syncs',
                  style: TextStyle(fontSize: 12, color: CrColors.muted)),
            ],
          ),
        ),
      ),
    );
  }
}

class _CardBox extends StatelessWidget {
  const _CardBox({required this.child, this.padding = EdgeInsets.zero});
  final Widget child;
  final EdgeInsets padding;

  @override
  Widget build(BuildContext context) => Container(
        padding: padding,
        decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(20)),
        child: child,
      );
}

class _LocationCard extends StatelessWidget {
  const _LocationCard({required this.locating, required this.position, required this.error, required this.onRetry});
  final bool locating;
  final Position? position;
  final String? error;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final pos = position;
    final title = locating
        ? 'Finding your location…'
        : pos != null
            ? 'Current location'
            : 'Location unavailable';
    final subtitle = pos != null
        ? '${pos.latitude.toStringAsFixed(4)}, ${pos.longitude.toStringAsFixed(4)} · accurate to ${pos.accuracy.round()} m'
        : (error ?? 'Getting a GPS fix');

    return _CardBox(
      child: Column(
        children: [
          Container(
            height: 110,
            decoration: const BoxDecoration(
              color: Color(0xFFDCE6D4),
              borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
            ),
            child: Center(
              child: Container(
                width: 72,
                height: 72,
                decoration: BoxDecoration(color: CrColors.accent.withValues(alpha: 0.18), shape: BoxShape.circle),
                child: Center(
                  child: locating
                      ? const SizedBox(width: 24, height: 24, child: CircularProgressIndicator(strokeWidth: 3))
                      : Container(
                          width: 24,
                          height: 24,
                          decoration: BoxDecoration(
                            color: pos != null ? CrColors.accent : CrColors.muted,
                            shape: BoxShape.circle,
                            border: Border.all(color: Colors.white, width: 4),
                          ),
                        ),
                ),
              ),
            ),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 14, 12, 14),
            child: Row(
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(title, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600)),
                      const SizedBox(height: 2),
                      Text(subtitle, style: mono(size: 13, weight: FontWeight.w500, color: CrColors.muted)),
                    ],
                  ),
                ),
                if (!locating)
                  OutlinedButton(
                    style: OutlinedButton.styleFrom(minimumSize: const Size(0, 40), padding: const EdgeInsets.symmetric(horizontal: 14)),
                    onPressed: onRetry,
                    child: const Text('Refresh'),
                  ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _StationTile extends StatelessWidget {
  const _StationTile({required this.office, required this.selected, required this.onTap});
  final Office office;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: selected ? CrColors.accentSoft : Colors.transparent,
      borderRadius: BorderRadius.circular(14),
      child: InkWell(
        borderRadius: BorderRadius.circular(14),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 4),
          child: Row(
            children: [
              Radio<Office>(value: office),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(office.name, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600)),
                    if (office.officeType != null)
                      Text(office.typeLabel, style: const TextStyle(fontSize: 12, color: CrColors.label)),
                  ],
                ),
              ),
              if (office.distanceKm != null)
                Padding(
                  padding: const EdgeInsets.only(right: 8),
                  child: Text('${office.distanceKm!.toStringAsFixed(1)} km',
                      style: TextStyle(
                        fontSize: 13,
                        fontWeight: FontWeight.w700,
                        color: selected ? CrColors.accent : CrColors.muted,
                      )),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _DiscBanner extends StatelessWidget {
  const _DiscBanner({required this.disc});
  final DiscInfo disc;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(color: CrColors.accentSoft, borderRadius: BorderRadius.circular(16)),
      child: Row(
        children: [
          const Icon(Icons.directions_car_rounded, color: CrColors.accent),
          const SizedBox(width: 10),
          Expanded(
            child: Text('Vehicle A: ${disc.licenceNumber} · ${disc.colourAndMake} ${disc.model}',
                style: const TextStyle(fontWeight: FontWeight.w600, color: CrColors.deep)),
          ),
        ],
      ),
    );
  }
}

class _InlineError extends StatelessWidget {
  const _InlineError(this.message);
  final String message;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(color: const Color(0xFFFBEDEB), borderRadius: BorderRadius.circular(12)),
        child: Text(message, style: const TextStyle(color: CrColors.danger)),
      );
}

/// Why the first station was picked (precinct or nearest), the metro / traffic office, and whether the officer changed it.
class _MatchNote extends StatelessWidget {
  const _MatchNote({required this.match, required this.overridden});
  final JurisdictionMatch match;
  final bool overridden;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(
          color: overridden ? CrColors.amberSoft : CrColors.accentSoft,
          borderRadius: BorderRadius.circular(14),
        ),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(overridden ? Icons.edit_location_alt_outlined : Icons.verified_user_outlined,
                size: 20, color: overridden ? CrColors.amberInk : CrColors.accent),
            const SizedBox(width: 10),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(overridden ? 'You chose a different station than suggested' : 'Suggested: ${match.station!.name}',
                      style: const TextStyle(fontWeight: FontWeight.w700, color: CrColors.ink)),
                  const SizedBox(height: 2),
                  Text(match.reason, style: const TextStyle(fontSize: 12.5, color: CrColors.label)),
                  if (match.metro != null)
                    Text('Metro / traffic: ${match.metro!.name}', style: const TextStyle(fontSize: 12.5, color: CrColors.muted)),
                ],
              ),
            ),
          ],
        ),
      );
}
