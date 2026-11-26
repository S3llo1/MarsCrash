import 'dart:async';
import 'dart:io';
import 'package:connectivity_plus/connectivity_plus.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_client.dart';
import '../../core/api_error.dart';
import '../../core/local_store.dart';
import '../attachments/attachments_repository.dart';
import '../auth/auth_controller.dart';
import '../capture/capture_repository.dart';
import '../crash_reports/reports_repository.dart';
import 'sync_models.dart';

const _outboxKey = 'outbox';
const _lastSyncedKey = 'sync.lastSyncedAt';
const _backoff = [
  Duration(seconds: 30),
  Duration(minutes: 2),
  Duration(minutes: 10),
  Duration(minutes: 30),
  Duration(hours: 1),
];

enum _Outcome { done, retryLater, offline, rejected }

/// Offline outbox. Every write goes through here and syncs on its own:
/// after a save, when the connection returns, when the app resumes, and every minute while open.
/// Jobs for one report run strictly in order (create → sections → photos).
class SyncController extends Notifier<SyncState> {
  LocalStore get _store => ref.read(localStoreProvider);

  @override
  SyncState build() {
    final raw = _store.get<List<dynamic>>(_outboxKey) ?? const [];
    final jobs = [for (final j in raw) SyncJob.fromJson(Map<String, dynamic>.from(j as Map))];
    final last = _store.get<String>(_lastSyncedKey);

    // Triggers
    final connectivity = Connectivity().onConnectivityChanged.listen((results) {
      final online = results.any((r) => r != ConnectivityResult.none);
      state = state.copyWith(online: online);
      if (online) Future.delayed(const Duration(seconds: 3), run); // let the link settle
    });
    final lifecycle = AppLifecycleListener(onResume: run);
    final timer = Timer.periodic(const Duration(minutes: 1), (_) {
      if (state.jobs.isNotEmpty) run();
    });
    ref.listen<AuthState>(authProvider, (_, next) {
      if (next.status == AuthStatus.signedIn) run();
    });
    ref.onDispose(() {
      connectivity.cancel();
      lifecycle.dispose();
      timer.cancel();
    });

    Future.microtask(() async {
      final results = await Connectivity().checkConnectivity();
      state = state.copyWith(online: results.any((r) => r != ConnectivityResult.none));
      await run();
    });

    return SyncState(jobs: jobs, lastSyncedAt: last == null ? null : DateTime.tryParse(last));
  }

  // ───────────── Public API ─────────────

  Future<void> enqueue(SyncJob job) async {
    final jobs = [...state.jobs];
    if (job.section != null) {
      // A newer save of the same section replaces the queued one.
      jobs.removeWhere((j) => j.reportId == job.reportId && j.section == job.section);
    }
    jobs.add(job);
    await _setJobs(jobs);
    unawaited(run());
  }

  /// Manual "Sync now": ignores backoff waits and retries rejected jobs once more.
  Future<void> syncNow() async {
    for (final j in state.jobs) {
      j.nextAttemptAt = null;
      if (j.state == JobState.rejected) j.state = JobState.pending;
    }
    await _setJobs([...state.jobs]);
    await run(force: true);
  }

  Future<void> retry(SyncJob job) async {
    job
      ..state = JobState.pending
      ..attempts = 0
      ..nextAttemptAt = null;
    await _setJobs([...state.jobs]);
    await run(force: true);
  }

  /// Drop a job. Discarding a report's create drops everything queued for that report.
  Future<void> discard(SyncJob job) async {
    final drop = job.kind == JobKind.createReport
        ? state.jobs.where((j) => j.reportId == job.reportId).toList()
        : [job];
    for (final j in drop) {
      _deleteFile(j);
    }
    await _setJobs(state.jobs.where((j) => !drop.contains(j)).toList());
    if (job.kind == JobKind.createReport) await _store.put('report.${job.reportId}', null);
    ref.invalidate(reportsProvider);
  }

  /// On sign-out: forget the queue and every offline copy.
  Future<void> clearAll() async {
    for (final j in state.jobs) {
      _deleteFile(j);
    }
    state = const SyncState();
    await _store.removeWhere((k) => k == _outboxKey || k == _lastSyncedKey || k.startsWith('report') || k.startsWith('lookup'));
  }

  // ───────────── Engine ─────────────

  Future<void> run({bool force = false}) async {
    if (state.running || state.jobs.isEmpty) return;
    if (ref.read(authProvider).status != AuthStatus.signedIn) return;

    state = state.copyWith(running: true);
    try {
      var progressed = true;
      while (progressed) {
        progressed = false;
        final blocked = <String>{}; // reports whose earlier job hasn't gone through

        for (final job in List.of(state.jobs)) {
          if (!state.jobs.contains(job) || blocked.contains(job.reportId)) continue;
          final waiting = job.nextAttemptAt != null && job.nextAttemptAt!.isAfter(DateTime.now());
          if (job.state == JobState.rejected || (!force && waiting)) {
            blocked.add(job.reportId);
            continue;
          }

          final outcome = await _execute(job);
          switch (outcome) {
            case _Outcome.done:
              _deleteFile(job);
              await _setJobs(state.jobs.where((j) => j.id != job.id).toList());
              final now = DateTime.now();
              state = state.copyWith(lastSyncedAt: now);
              await _store.put(_lastSyncedKey, now.toIso8601String());
              ref.invalidate(serverReportsProvider);
              ref.invalidate(reportDetailProvider(job.reportId));
              progressed = true;
            case _Outcome.offline:
              return; // no point trying the rest
            case _Outcome.retryLater:
            case _Outcome.rejected:
              blocked.add(job.reportId);
          }
        }
      }
    } finally {
      state = state.copyWith(running: false, progress: const {});
    }
  }

  Future<_Outcome> _execute(SyncJob job) async {
    final dio = ref.read(dioProvider);
    try {
      switch (job.kind) {
        case JobKind.createReport:
          await dio.post('/api/crash-reports', data: job.payload);
        case JobKind.saveSectionB:
          await dio.put('/api/crash-reports/${job.reportId}/section-b', data: job.payload);
        case JobKind.saveSection:
          final letter = (job.payload['section'] as String).toLowerCase();
          await dio.put('/api/crash-reports/${job.reportId}/section-$letter', data: job.payload['body']);
        case JobKind.uploadAttachment:
          final path = job.payload['filePath'] as String;
          if (!await File(path).exists()) {
            job
              ..state = JobState.rejected
              ..lastError = 'The photo file is no longer on this phone.';
            await _persist();
            return _Outcome.rejected;
          }
          await ref.read(attachmentsRepositoryProvider).upload(
                reportId: job.reportId,
                filePath: path,
                fileName: job.payload['fileName'] as String,
                category: job.payload['category'] as String,
                onProgress: (p) => state = state.copyWith(progress: {...state.progress, job.id: p}),
              );
      }
      return _Outcome.done;
    } catch (e) {
      final err = ApiException.from(e);
      final code = err.statusCode;
      job
        ..attempts += 1
        ..lastError = err.message;

      if (code == null || code >= 500 || code == 408 || code == 429) {
        job.nextAttemptAt = DateTime.now().add(_backoff[(job.attempts - 1).clamp(0, _backoff.length - 1)]);
        await _persist();
        return code == null ? _Outcome.offline : _Outcome.retryLater;
      }
      if (code == 401) {
        await _persist();
        return _Outcome.offline; // session gone; resumes after sign-in
      }
      job.state = JobState.rejected; // 400/403/404/409: same data will fail again
      await _persist();
      return _Outcome.rejected;
    }
  }

  // ───────────── Storage ─────────────

  Future<void> _setJobs(List<SyncJob> jobs) async {
    state = state.copyWith(jobs: jobs);
    await _persist();
  }

  Future<void> _persist() {
    state = state.copyWith(jobs: [...state.jobs]); // new list so listeners rebuild
    return _store.put(_outboxKey, [for (final j in state.jobs) j.toJson()]);
  }

  void _deleteFile(SyncJob job) {
    final path = job.payload['filePath'] as String?;
    if (path != null) {
      final f = File(path);
      if (f.existsSync()) f.deleteSync();
    }
  }
}

final syncProvider = NotifierProvider<SyncController, SyncState>(SyncController.new);
