import 'dart:convert';
import 'dart:io';
import 'dart:math';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:path_provider/path_provider.dart';

/// Small JSON key/value store in the app's private folder.
/// Holds the sync outbox and offline copies of reports and lookups.
class LocalStore {
  LocalStore._(this._file, this.filesDir, this._data);

  final File _file;
  final Directory filesDir; // outbox photos live here until uploaded
  final Map<String, dynamic> _data;
  Future<void> _writing = Future.value();

  static Future<LocalStore> open() async {
    final dir = await getApplicationDocumentsDirectory();
    final file = File('${dir.path}/mars_store.json');
    final filesDir = Directory('${dir.path}/outbox_files');
    if (!await filesDir.exists()) await filesDir.create(recursive: true);

    var data = <String, dynamic>{};
    if (await file.exists()) {
      try {
        data = jsonDecode(await file.readAsString()) as Map<String, dynamic>;
      } catch (_) {
        data = {}; // corrupt file: start clean rather than crash
      }
    }
    return LocalStore._(file, filesDir, data);
  }

  T? get<T>(String key) => _data[key] as T?;

  Future<void> put(String key, Object? value) {
    if (value == null) {
      _data.remove(key);
    } else {
      _data[key] = value;
    }
    return _flush();
  }

  Future<void> removeWhere(bool Function(String key) test) {
    _data.removeWhere((k, _) => test(k));
    return _flush();
  }

  // Writes are serialised and atomic (temp file, then rename).
  Future<void> _flush() {
    _writing = _writing.then((_) async {
      final tmp = File('${_file.path}.tmp');
      await tmp.writeAsString(jsonEncode(_data), flush: true);
      await tmp.rename(_file.path);
    });
    return _writing;
  }
}

final localStoreProvider = Provider<LocalStore>(
  (ref) => throw UnimplementedError('LocalStore is opened in main() and overridden there'),
);

/// Random v4 GUID, used as the report id from the phone (ClientReportId) and for job ids.
String newGuid() {
  final r = Random.secure();
  final b = List<int>.generate(16, (_) => r.nextInt(256));
  b[6] = (b[6] & 0x0f) | 0x40;
  b[8] = (b[8] & 0x3f) | 0x80;
  final h = b.map((x) => x.toRadixString(16).padLeft(2, '0')).join();
  return '${h.substring(0, 8)}-${h.substring(8, 12)}-${h.substring(12, 16)}-${h.substring(16, 20)}-${h.substring(20)}';
}
