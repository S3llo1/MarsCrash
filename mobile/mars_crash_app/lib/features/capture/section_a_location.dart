import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:latlong2/latlong.dart';
import '../../shared/widgets/location_map.dart';
import '../jurisdictions/jurisdiction_repository.dart';
import '../../core/theme.dart';
import '../sync/sync_controller.dart';
import 'capture_models.dart';
import 'capture_repository.dart';
import 'form_kit.dart';

const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const _speeds = ['40', '60', '80', '100', '120'];
const _compass = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];

/// Section A · header & crash location (CR1 page 1 top). Same payload as the web.
class SectionALocation extends ConsumerStatefulWidget {
  const SectionALocation({super.key, required this.report, required this.readOnly, required this.onSaved});
  final ReportDetail report;
  final bool readOnly;
  final VoidCallback onSaved;

  @override
  ConsumerState<SectionALocation> createState() => _SectionALocationState();
}

class _SectionALocationState extends ConsumerState<SectionALocation> {
  late final Map<String, String> f; // text fields by API name
  late DateTime _date;
  late TimeOfDay _time;
  late bool? _builtUp;
  late String _compassDir;
  bool _locating = false;
  bool _saving = false;
  int _rev = 0;

  @override
  void initState() {
    super.initState();
    final loc = widget.report.map('location');
    String v(String k) => s(loc[k]);

    f = {
      for (final k in const [
        'sapsArea', 'casNumber', 'crNumber', 'incidentReportNumber', 'roadNumber', 'kmMarkerNumber',
        'streetOrRoadName', 'townAtIntersection', 'townOrBetween', 'suburb', 'cityOrTown', 'betweenTowns',
        'ruralAtIntersection', 'ruralApproxKm', 'ruralFromPoint', 'ruralMarkerRoadSection', 'ruralMarkerKm',
        'ruralNextCityTown', 'gpsX', 'gpsY',
      ])
        k: v(k),
      'formOfCurrent': loc['formOfCurrent'] == null ? '1' : v('formOfCurrent'),
      'formOfTotal': loc['formOfTotal'] == null ? '1' : v('formOfTotal'),
      'noOfAppendices': loc['noOfAppendices'] == null ? '0' : v('noOfAppendices'),
      'numberOfVehiclesInvolved': loc['numberOfVehiclesInvolved'] == null ? '2' : v('numberOfVehiclesInvolved'),
      'speedLimitKmh': v('speedLimitKmh'),
    };
    // Older reports only have the composites: take their first segment.
    if (f['townAtIntersection']!.isEmpty) f['townAtIntersection'] = v('intersectionWith').split(' | ').first;
    if (f['ruralFromPoint']!.isEmpty) f['ruralFromPoint'] = v('ruralFromDescription').split(' | ').first;

    _date = DateTime.tryParse(v('crashDate')) ?? DateTime.now();
    final t = v('crashTime').split(':');
    _time = t.length >= 2
        ? TimeOfDay(hour: int.tryParse(t[0]) ?? 12, minute: int.tryParse(t[1]) ?? 0)
        : TimeOfDay.now();
    _builtUp = loc['isBuiltUpArea'] as bool? ?? true;
    _compassDir = v('compassDirection');
  }

  void _set(String key, String value) {
    f[key] = value;
    if (key == 'gpsX' || key == 'gpsY') setState(() {}); // keep the map pin on the typed co-ordinates
  }

  /// The pin from the GPS fields (X = longitude, Y = latitude), or null while either is blank or out of range.
  LatLng? get _pin {
    final lng = double.tryParse(f['gpsX']!), lat = double.tryParse(f['gpsY']!);
    if (lat == null || lng == null || lat.abs() > 90 || lng.abs() > 180) return null;
    return LatLng(lat, lng);
  }

  /// Up to 8 stations within 25 km of the pin, from the cached national list (works offline).
  List<MapPlace> _nearbyStations() {
    final pin = _pin;
    final offices = ref.watch(officeDirectoryProvider).value;
    if (pin == null || offices == null) return const [];
    final near = [
      for (final o in offices)
        if (o.lat != null && o.lng != null) o.withDistance(haversineKm(pin.latitude, pin.longitude, o.lat!, o.lng!)),
    ]..removeWhere((o) => o.distanceKm! > 25);
    near.sort((a, b) => a.distanceKm!.compareTo(b.distanceKm!));
    return [
      for (final o in near.take(8))
        MapPlace(point: LatLng(o.lat!, o.lng!), label: '${o.name} · ${o.distanceKm!.toStringAsFixed(1)} km', secondary: !o.isSaps),
    ];
  }

  void _pickOnMap(LatLng p) => setState(() {
        f['gpsX'] = p.longitude.toStringAsFixed(6);
        f['gpsY'] = p.latitude.toStringAsFixed(6);
        _rev++;
      });

  Future<void> _pickDate() async {
    final d = await showDatePicker(
      context: context,
      initialDate: _date,
      firstDate: DateTime(2000),
      lastDate: DateTime.now(),
    );
    if (d != null) setState(() => _date = d);
  }

  Future<void> _pickTime() async {
    final t = await showTimePicker(context: context, initialTime: _time);
    if (t != null) setState(() => _time = t);
  }

  Future<void> _useGps() async {
    setState(() => _locating = true);
    try {
      var p = await Geolocator.checkPermission();
      if (p == LocationPermission.denied) p = await Geolocator.requestPermission();
      if (p == LocationPermission.denied || p == LocationPermission.deniedForever) throw 'Location permission was not granted.';
      final pos = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.high, timeLimit: Duration(seconds: 20)),
      );
      setState(() {
        f['gpsX'] = pos.longitude.toStringAsFixed(6); // X = longitude
        f['gpsY'] = pos.latitude.toStringAsFixed(6); // Y = latitude
        _rev++;
      });
    } catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    } finally {
      if (mounted) setState(() => _locating = false);
    }
  }

  Map<String, dynamic> _body() {
    String two(int n) => n.toString().padLeft(2, '0');
    final ruralComposite = [
      f['ruralFromPoint']!,
      if (f['ruralApproxKm']!.isNotEmpty) '${f['ruralApproxKm']}km $_compassDir',
      if (f['ruralNextCityTown']!.isNotEmpty) 'AND ${f['ruralNextCityTown']}',
    ].where((x) => x.trim().isNotEmpty).join(' | ');
    final intersectionComposite = [
      f['townAtIntersection']!.isNotEmpty ? f['townAtIntersection']! : f['ruralAtIntersection']!,
      if (f['townOrBetween']!.isNotEmpty) 'BETW ${f['townOrBetween']}',
    ].where((x) => x.trim().isNotEmpty).join(' | ');

    return {
      'sapsArea': orNull(f['sapsArea']!),
      'formOfCurrent': toInt(f['formOfCurrent']!) ?? 1,
      'formOfTotal': toInt(f['formOfTotal']!) ?? 1,
      'noOfAppendices': toInt(f['noOfAppendices']!) ?? 0,
      'casNumber': orNull(f['casNumber']!),
      'crNumber': orNull(f['crNumber']!),
      'incidentReportNumber': orNull(f['incidentReportNumber']!),
      'crashDate': '${_date.year}-${two(_date.month)}-${two(_date.day)}',
      'crashTime': '${two(_time.hour)}:${two(_time.minute)}:00',
      'numberOfVehiclesInvolved': toInt(f['numberOfVehiclesInvolved']!) ?? 1,
      'isBuiltUpArea': _builtUp ?? true,
      'speedLimitKmh': toInt(f['speedLimitKmh']!),
      'roadNumber': orNull(f['roadNumber']!),
      'kmMarkerNumber': orNull(f['kmMarkerNumber']!) ?? orNull(f['ruralMarkerKm']!),
      'streetOrRoadName': orNull(f['streetOrRoadName']!),
      'gpsX': toNum(f['gpsX']!),
      'gpsY': toNum(f['gpsY']!),
      'townAtIntersection': orNull(f['townAtIntersection']!),
      'townOrBetween': orNull(f['townOrBetween']!),
      'suburb': orNull(f['suburb']!),
      'cityOrTown': orNull(f['cityOrTown']!) ?? orNull(f['betweenTowns']!),
      'betweenTowns': orNull(f['betweenTowns']!),
      'ruralAtIntersection': orNull(f['ruralAtIntersection']!),
      'ruralApproxKm': toNum(f['ruralApproxKm']!),
      'compassDirection': orNull(_compassDir),
      'ruralFromPoint': orNull(f['ruralFromPoint']!),
      'ruralMarkerRoadSection': orNull(f['ruralMarkerRoadSection']!),
      'ruralMarkerKm': orNull(f['ruralMarkerKm']!),
      'ruralNextCityTown': orNull(f['ruralNextCityTown']!),
      // Legacy composites, kept for older consumers (same as the web)
      'intersectionWith': orNull(intersectionComposite),
      'ruralFromDescription': orNull(ruralComposite),
    };
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      await ref.read(captureRepositoryProvider)
          .queueSection(ref.read(syncProvider.notifier), widget.report.id, 'A', 'Location', _body());
      ref.invalidate(reportDetailProvider(widget.report.id));
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Section A saved')));
      widget.onSaved();
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Widget _field(String key, String label, {bool numeric = false, String? hint, bool code = false}) => LabeledField(
        fieldKey: '$key-$_rev',
        label: label,
        value: f[key]!,
        numeric: numeric,
        hint: hint,
        code: code,
        onChanged: (v) => _set(key, v),
      );

  Widget _boxes(String key, String label, {int? cells, List<int>? groups, bool numeric = false}) => CrBoxes(
        key: ValueKey('$key-$_rev'),
        label: label,
        value: f[key]!,
        cells: cells,
        groups: groups,
        numeric: numeric,
        onChanged: (v) => _set(key, v),
      );

  @override
  Widget build(BuildContext context) {
    final editable = widget.report.isEditable && !widget.readOnly;
    final time = '${_time.hour.toString().padLeft(2, '0')}:${_time.minute.toString().padLeft(2, '0')}';

    return SectionScaffold(
      letter: 'A',
      title: 'Location',
      editable: editable,
      saving: _saving,
      onSave: _save,
      saveLabel: 'Save & continue to B',
      children: [
        FormCard(title: 'Reference', children: [
          _field('sapsArea', 'SAPS area'),
          _boxes('casNumber', 'CAS number', groups: const [4, 2, 4], numeric: true),
          _boxes('crNumber', 'CR number', cells: 10),
          _boxes('incidentReportNumber', 'Incident report number', cells: 10),
          Wrap(
            spacing: 18,
            runSpacing: 12,
            children: [
              SizedBox(width: 72, child: _boxes('formOfCurrent', 'Form', cells: 2, numeric: true)),
              SizedBox(width: 72, child: _boxes('formOfTotal', 'of', cells: 2, numeric: true)),
              SizedBox(width: 100, child: _boxes('noOfAppendices', 'Appendices', cells: 2, numeric: true)),
            ],
          ),
        ]),
        FormCard(title: 'When', children: [
          FieldRow(
            left: PickerField(
              label: 'Date',
              text: '${_date.day} ${_months[_date.month - 1]} ${_date.year}',
              icon: Icons.calendar_today_outlined,
              onTap: _pickDate,
            ),
            right: PickerField(label: 'Time', text: time, icon: Icons.schedule_rounded, onTap: _pickTime),
          ),
          SizedBox(width: 120, child: _boxes('numberOfVehiclesInvolved', 'Vehicles involved', cells: 2, numeric: true)),
        ]),
        FormCard(title: 'Crash location', children: [
          YesNo(
            label: 'Area',
            yes: 'Built-up',
            no: 'Freeway / rural',
            value: _builtUp,
            onChanged: (v) => setState(() => _builtUp = v),
          ),
          OptionGroup(
            label: 'Speed limit (km/h)',
            showCodes: false,
            options: [for (final sp in _speeds) CodeOption(sp, sp)],
            value: f['speedLimitKmh']!.isEmpty ? null : f['speedLimitKmh'],
            onChanged: (v) => setState(() => f['speedLimitKmh'] = v ?? ''),
          ),
          _boxes('roadNumber', 'Road number', cells: 5),
          _boxes('kmMarkerNumber', 'Km marker', cells: 5, numeric: true),
          Row(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Expanded(child: _field('gpsY', 'GPS latitude', numeric: true, code: true)),
              const SizedBox(width: 10),
              Expanded(child: _field('gpsX', 'GPS longitude', numeric: true, code: true)),
              const SizedBox(width: 8),
              SizedBox(
                height: 54,
                child: IconButton.filledTonal(
                  tooltip: 'Use my location',
                  style: IconButton.styleFrom(backgroundColor: CrColors.accentSoft, foregroundColor: CrColors.accent),
                  onPressed: _locating ? null : _useGps,
                  icon: _locating
                      ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2))
                      : const Icon(Icons.my_location_rounded),
                ),
              ),
            ],
          ),
          LocationMap(point: _pin, onPick: editable ? _pickOnMap : null, places: _nearbyStations()),
        ]),
        if (_builtUp != false)
          FormCard(title: 'Town / city', children: [
            _field('streetOrRoadName', 'Street or road name'),
            _field('townAtIntersection', 'At intersection with'),
            _field('townOrBetween', 'Or between'),
            FieldRow(left: _field('suburb', 'Suburb'), right: _field('cityOrTown', 'City / town')),
            _field('betweenTowns', 'Between towns'),
          ])
        else
          FormCard(title: 'Freeway / rural', children: [
            _field('streetOrRoadName', 'Road name'),
            _field('ruralAtIntersection', 'At intersection with'),
            _field('ruralApproxKm', 'Approx. distance (km)', numeric: true),
            OptionGroup(
              label: 'Direction',
              showCodes: false,
              options: [for (final c in _compass) CodeOption(c, c)],
              value: _compassDir.isEmpty ? null : _compassDir,
              onChanged: (v) => setState(() => _compassDir = v ?? ''),
            ),
            _field('ruralFromPoint', 'From (town / landmark)'),
            _boxes('ruralMarkerRoadSection', 'Marker: road section', cells: 5),
            _boxes('ruralMarkerKm', 'Marker: km', cells: 5, numeric: true),
            _field('ruralNextCityTown', 'And next city / town'),
          ]),
      ],
    );
  }
}
