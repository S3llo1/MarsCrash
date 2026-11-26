import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import 'sync_controller.dart';
import 'sync_models.dart';

/// Sync runs on its own. This screen explains what's waiting, and offers
/// "Sync now" only when something is stuck.
class SyncScreen extends ConsumerWidget {
  const SyncScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final s = ref.watch(syncProvider);
    final stuck = s.stuck;
    final waiting = s.waiting;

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
        title: const Text('Sync', style: TextStyle(fontSize: 17, fontWeight: FontWeight.w700)),
        centerTitle: true,
      ),
      body: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
        children: [
          _StatusHero(state: s),
          if (stuck.isNotEmpty) ...[
            const SizedBox(height: 14),
            FilledButton.icon(
              onPressed: s.running ? null : () => ref.read(syncProvider.notifier).syncNow(),
              icon: s.running
                  ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                  : const Icon(Icons.sync_rounded),
              label: Text(s.running ? 'Syncing…' : 'Sync now'),
            ),
          ],
          if (stuck.isNotEmpty) ...[
            const SizedBox(height: 24),
            const _Title('Needs attention'),
            for (final j in stuck) ...[
              _StuckCard(job: j, online: s.online),
              const SizedBox(height: 10),
            ],
          ],
          if (waiting.isNotEmpty) ...[
            const SizedBox(height: 24),
            _Title(s.online ? 'In the queue' : 'Waiting for signal'),
            Container(
              decoration: BoxDecoration(
                color: Colors.white,
                borderRadius: BorderRadius.circular(20),
                border: Border.all(color: CrColors.divider),
              ),
              child: Column(
                children: [
                  for (var i = 0; i < waiting.length; i++) ...[
                    if (i > 0) const Divider(height: 1, indent: 64, color: CrColors.divider),
                    _WaitingRow(job: waiting[i], progress: s.progress[waiting[i].id], online: s.online),
                  ],
                ],
              ),
            ),
          ],
          const SizedBox(height: 24),
          const _HowItWorks(),
        ],
      ),
    );
  }
}

class _StatusHero extends StatelessWidget {
  const _StatusHero({required this.state});
  final SyncState state;

  @override
  Widget build(BuildContext context) {
    final s = state;
    final stuck = s.stuck.length;
    final total = s.jobs.length;

    final (IconData icon, Color tint, String title, String subtitle) = switch (true) {
      _ when stuck > 0 => (
          Icons.warning_amber_rounded,
          const Color(0xFFF5B66B),
          '$stuck ${stuck == 1 ? 'item needs' : 'items need'} attention',
          'Check the reason below, fix it if needed, then sync.',
        ),
      _ when s.running => (Icons.sync_rounded, CrColors.scanGreen, 'Syncing…', '$total ${total == 1 ? 'item' : 'items'} going up'),
      _ when total > 0 && !s.online => (
          Icons.cloud_off_rounded,
          Colors.white70,
          '$total saved on this phone',
          'They upload by themselves when you have signal.',
        ),
      _ when total > 0 => (Icons.cloud_upload_outlined, CrColors.scanGreen, '$total in the queue', 'Uploading shortly.'),
      _ => (Icons.cloud_done_rounded, CrColors.scanGreen, 'Everything is up to date', 'All reports and photos are on the server.'),
    };

    return Container(
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(color: CrColors.deep, borderRadius: BorderRadius.circular(24)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: 52,
            height: 52,
            decoration: BoxDecoration(color: Colors.white.withValues(alpha: 0.10), borderRadius: BorderRadius.circular(16)),
            child: Icon(icon, color: tint, size: 28),
          ),
          const SizedBox(height: 16),
          Text(title, style: const TextStyle(color: Colors.white, fontSize: 20, fontWeight: FontWeight.w700)),
          const SizedBox(height: 4),
          Text(subtitle, style: const TextStyle(color: CrColors.mint, fontSize: 13, height: 1.4)),
          const SizedBox(height: 16),
          Row(
            children: [
              _Pill(
                icon: s.online ? Icons.wifi_rounded : Icons.wifi_off_rounded,
                text: s.online ? 'Online' : 'Offline',
              ),
              const SizedBox(width: 8),
              _Pill(
                icon: Icons.history_rounded,
                text: s.lastSyncedAt == null ? 'Not synced yet' : 'Last synced ${relativeTime(s.lastSyncedAt!).toLowerCase()}',
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _Pill extends StatelessWidget {
  const _Pill({required this.icon, required this.text});
  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
        decoration: BoxDecoration(color: Colors.white.withValues(alpha: 0.10), borderRadius: BorderRadius.circular(20)),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 14, color: Colors.white),
            const SizedBox(width: 6),
            Text(text, style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w600)),
          ],
        ),
      );
}

class _Title extends StatelessWidget {
  const _Title(this.text);
  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.only(left: 2, bottom: 10),
        child: Text(text.toUpperCase(),
            style: const TextStyle(fontSize: 11, letterSpacing: 1.1, fontWeight: FontWeight.w700, color: CrColors.muted)),
      );
}

String _reason(SyncJob j, bool online) {
  if (j.state == JobState.rejected) return j.lastError ?? 'The server did not accept this.';
  if (j.attempts >= 5) return 'Failed ${j.attempts} times. ${j.lastError ?? ''}'.trim();
  final mins = DateTime.now().difference(j.createdAt).inMinutes;
  return online ? 'Waiting $mins min with a connection' : 'No connection for $mins min';
}

class _StuckCard extends ConsumerWidget {
  const _StuckCard({required this.job, required this.online});
  final SyncJob job;
  final bool online;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final rejected = job.state == JobState.rejected;
    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: rejected ? const Color(0xFFE8C9C5) : const Color(0xFFF2D9B8)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              Container(
                width: 42,
                height: 42,
                decoration: BoxDecoration(
                  color: rejected ? const Color(0xFFFBEDEB) : CrColors.amberSoft,
                  borderRadius: BorderRadius.circular(13),
                ),
                child: Icon(job.kind.icon, color: rejected ? CrColors.danger : CrColors.amberInk, size: 21),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(job.title, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
                    const SizedBox(height: 2),
                    Text('Saved ${relativeTime(job.createdAt).toLowerCase()}',
                        style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(color: CrColors.field, borderRadius: BorderRadius.circular(12)),
            child: Text(_reason(job, online),
                style: TextStyle(fontSize: 13, color: rejected ? CrColors.danger : CrColors.label, height: 1.35)),
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              TextButton(
                style: TextButton.styleFrom(foregroundColor: CrColors.muted),
                onPressed: () => _confirmDiscard(context, ref),
                child: const Text('Discard'),
              ),
              const Spacer(),
              if (job.kind != JobKind.createReport || !rejected)
                TextButton(
                  onPressed: () => context.push('/reports/${job.reportId}/capture'),
                  child: const Text('Open report'),
                ),
              const SizedBox(width: 4),
              FilledButton(
                style: FilledButton.styleFrom(
                  minimumSize: const Size(0, 40),
                  padding: const EdgeInsets.symmetric(horizontal: 18),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
                onPressed: () => ref.read(syncProvider.notifier).retry(job),
                child: const Text('Retry'),
              ),
            ],
          ),
        ],
      ),
    );
  }

  Future<void> _confirmDiscard(BuildContext context, WidgetRef ref) async {
    final isCreate = job.kind == JobKind.createReport;
    final yes = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Discard this change?'),
        content: Text(isCreate
            ? 'The report and everything queued for it will be removed from this phone.'
            : 'This change will not reach the server.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Keep')),
          TextButton(
            style: TextButton.styleFrom(foregroundColor: CrColors.danger),
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Discard'),
          ),
        ],
      ),
    );
    if (yes == true) await ref.read(syncProvider.notifier).discard(job);
  }
}

class _WaitingRow extends StatelessWidget {
  const _WaitingRow({required this.job, required this.progress, required this.online});
  final SyncJob job;
  final double? progress;
  final bool online;

  @override
  Widget build(BuildContext context) {
    final next = job.nextAttemptAt;
    final status = progress != null
        ? 'Uploading ${(progress! * 100).round()}%'
        : !online
            ? 'Waiting for signal'
            : next != null && next.isAfter(DateTime.now())
                ? 'Next try in ${_inWords(next.difference(DateTime.now()))}'
                : 'Queued';

    return Padding(
      padding: const EdgeInsets.all(12),
      child: Row(
        children: [
          Container(
            width: 40,
            height: 40,
            decoration: BoxDecoration(color: CrColors.accentSoft, borderRadius: BorderRadius.circular(12)),
            child: Icon(job.kind.icon, size: 20, color: CrColors.accent),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(job.title, style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600)),
                const SizedBox(height: 2),
                Text(status, style: const TextStyle(fontSize: 12, color: CrColors.muted)),
              ],
            ),
          ),
          if (progress != null)
            SizedBox(
              width: 22,
              height: 22,
              child: CircularProgressIndicator(value: progress, strokeWidth: 3, color: CrColors.accent),
            ),
        ],
      ),
    );
  }

  static String _inWords(Duration d) => d.inMinutes >= 1 ? '${d.inMinutes} min' : '${d.inSeconds.clamp(1, 59)} s';
}

class _HowItWorks extends StatelessWidget {
  const _HowItWorks();

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(color: CrColors.field, borderRadius: BorderRadius.circular(18)),
      child: const Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(Icons.info_outline_rounded, size: 18, color: CrColors.muted),
          SizedBox(width: 10),
          Expanded(
            child: Text(
              'Everything you capture is saved on this phone first and uploads by itself: after each save, '
              'when signal returns and when you reopen the app. You only need this screen if something is stuck.',
              style: TextStyle(fontSize: 12, color: CrColors.label, height: 1.45),
            ),
          ),
        ],
      ),
    );
  }
}
