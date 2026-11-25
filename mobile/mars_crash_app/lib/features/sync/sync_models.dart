import 'package:flutter/material.dart';

enum JobKind {
  createReport('Create report', Icons.note_add_outlined),
  saveSectionB('Section B · Vehicles', Icons.directions_car_outlined),
  saveSection('Section save', Icons.save_outlined),
  uploadAttachment('Photo upload', Icons.photo_outlined);

  const JobKind(this.label, this.icon);
  final String label;
  final IconData icon;
}

enum JobState { pending, rejected }

/// One queued write to the API. Persisted in the local store until it succeeds.
class SyncJob {
  SyncJob({
    required this.id,
    required this.kind,
    required this.reportId,
    required this.payload,
    required this.createdAt,
    this.attempts = 0,
    this.nextAttemptAt,
    this.state = JobState.pending,
    this.lastError,
  });

  final String id;
  final JobKind kind;
  final String reportId;
  final Map<String, dynamic> payload;
  final DateTime createdAt;
  int attempts;
  DateTime? nextAttemptAt;
  JobState state;
  String? lastError;

  String get title => switch (kind) {
        JobKind.uploadAttachment => payload['label'] as String? ?? kind.label,
        JobKind.saveSection => 'Section ${payload['section']} · ${payload['title'] ?? 'save'}',
        _ => kind.label,
      };

  /// Section letter for section saves (B included).
  String? get section => kind == JobKind.saveSectionB ? 'B' : payload['section'] as String?;

  Map<String, dynamic> toJson() => {
        'id': id,
        'kind': kind.name,
        'reportId': reportId,
        'payload': payload,
        'createdAt': createdAt.toIso8601String(),
        'attempts': attempts,
        'nextAttemptAt': nextAttemptAt?.toIso8601String(),
        'state': state.name,
        'lastError': lastError,
      };

  factory SyncJob.fromJson(Map<String, dynamic> j) => SyncJob(
        id: j['id'] as String,
        kind: JobKind.values.byName(j['kind'] as String),
        reportId: j['reportId'] as String,
        payload: Map<String, dynamic>.from(j['payload'] as Map),
        createdAt: DateTime.parse(j['createdAt'] as String),
        attempts: (j['attempts'] as num?)?.toInt() ?? 0,
        nextAttemptAt: j['nextAttemptAt'] == null ? null : DateTime.parse(j['nextAttemptAt'] as String),
        state: JobState.values.byName(j['state'] as String? ?? 'pending'),
        lastError: j['lastError'] as String?,
      );
}

class SyncState {
  const SyncState({
    this.jobs = const [],
    this.running = false,
    this.online = true,
    this.lastSyncedAt,
    this.progress = const {},
  });

  final List<SyncJob> jobs;
  final bool running;
  final bool online;
  final DateTime? lastSyncedAt;
  final Map<String, double> progress; // upload progress per job id

  /// Rejected by the server, failed 5+ times, or waiting 30+ min while online.
  bool isStuck(SyncJob j) =>
      j.state == JobState.rejected ||
      j.attempts >= 5 ||
      (online && DateTime.now().difference(j.createdAt) > const Duration(minutes: 30));

  List<SyncJob> get stuck => jobs.where(isStuck).toList();
  List<SyncJob> get waiting => jobs.where((j) => !isStuck(j)).toList();
  bool hasJobsFor(String reportId) => jobs.any((j) => j.reportId == reportId);
  bool isStuckFor(String reportId) => jobs.any((j) => j.reportId == reportId && isStuck(j));

  SyncState copyWith({
    List<SyncJob>? jobs,
    bool? running,
    bool? online,
    DateTime? lastSyncedAt,
    Map<String, double>? progress,
  }) =>
      SyncState(
        jobs: jobs ?? this.jobs,
        running: running ?? this.running,
        online: online ?? this.online,
        lastSyncedAt: lastSyncedAt ?? this.lastSyncedAt,
        progress: progress ?? this.progress,
      );
}
