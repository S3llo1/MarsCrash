import 'dart:io';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:image_picker/image_picker.dart';
import '../../core/local_store.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import '../capture/capture_models.dart';
import '../capture/capture_repository.dart';
import '../sync/sync_controller.dart';
import '../sync/sync_models.dart';
import 'attachment_models.dart';
import 'attachments_repository.dart';

/// Evidence for one report: add photos, watch uploads, browse what the server holds.
class AttachmentsScreen extends ConsumerStatefulWidget {
  const AttachmentsScreen({super.key, required this.reportId});
  final String reportId;

  @override
  ConsumerState<AttachmentsScreen> createState() => _AttachmentsScreenState();
}

class _AttachmentsScreenState extends ConsumerState<AttachmentsScreen> {
  final _picker = ImagePicker();

  Future<void> _add(ImageSource source) async {
    final category = await showModalBottomSheet<EvidenceCategory>(
      context: context,
      builder: (ctx) => const _CategorySheet(),
    );
    if (category == null) return;

    final List<XFile> files;
    // maxWidth + quality keep uploads around 300–600 KB as JPEG.
    if (source == ImageSource.camera) {
      final f = await _picker.pickImage(source: ImageSource.camera, maxWidth: 1920, imageQuality: 80);
      files = f == null ? const [] : [f];
    } else {
      files = await _picker.pickMultiImage(maxWidth: 1920, imageQuality: 80);
    }
    if (files.isEmpty || !mounted) return;

    // Copy into the app's own folder (picker files are temporary), then queue the upload.
    final store = ref.read(localStoreProvider);
    final sync = ref.read(syncProvider.notifier);
    for (final f in files) {
      final jobId = newGuid();
      final ext = f.name.toLowerCase().endsWith('.png') ? 'png' : 'jpg';
      final dest = '${store.filesDir.path}/$jobId.$ext';
      await File(f.path).copy(dest);
      await sync.enqueue(SyncJob(
        id: jobId,
        kind: JobKind.uploadAttachment,
        reportId: widget.reportId,
        createdAt: DateTime.now(),
        payload: {
          'filePath': dest,
          'fileName': f.name,
          'category': category.apiName,
          'label': category.label,
        },
      ));
    }
  }

  @override
  Widget build(BuildContext context) {
    final detail = ref.watch(reportDetailProvider(widget.reportId));
    final sync = ref.watch(syncProvider);
    final uploads = sync.jobs
        .where((j) => j.reportId == widget.reportId && j.kind == JobKind.uploadAttachment)
        .toList();
    final report = detail.value;
    final editable = report?.isEditable ?? false;
    final items = (report?.attachments ?? const <Attachment>[]).where((a) => !a.isSignature && !a.isSketch).toList();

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
        title: Column(
          children: [
            const Text('Evidence', style: TextStyle(fontSize: 17, fontWeight: FontWeight.w700)),
            if (report != null) Text(report.marsId, style: mono(size: 12, weight: FontWeight.w600, color: CrColors.muted)),
          ],
        ),
        centerTitle: true,
      ),
      body: RefreshIndicator(
        color: CrColors.accent,
        onRefresh: () => ref.refresh(reportDetailProvider(widget.reportId).future),
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
          children: [
            if (editable) ...[
              Row(
                children: [
                  _AddTile(
                    icon: Icons.photo_camera_outlined,
                    title: 'Take photo',
                    subtitle: 'Damage or scene',
                    primary: true,
                    onTap: () => _add(ImageSource.camera),
                  ),
                  const SizedBox(width: 12),
                  _AddTile(
                    icon: Icons.photo_library_outlined,
                    title: 'From gallery',
                    subtitle: 'Pick several',
                    onTap: () => _add(ImageSource.gallery),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              const Text('Photos are resized before upload to save data.',
                  style: TextStyle(fontSize: 12, color: CrColors.muted)),
              const SizedBox(height: 20),
            ],
            if (uploads.isNotEmpty) ...[
              _SectionTitle(sync.online ? 'Uploading' : 'Waiting for signal'),
              for (final j in uploads) ...[
                _UploadRow(
                  job: j,
                  progress: sync.progress[j.id],
                  stuck: sync.isStuck(j),
                  online: sync.online,
                  onRetry: () => ref.read(syncProvider.notifier).retry(j),
                  onDiscard: () => ref.read(syncProvider.notifier).discard(j),
                ),
                const SizedBox(height: 8),
              ],
              const SizedBox(height: 12),
            ],
            _SectionTitle(items.isEmpty ? 'On this report' : 'On this report · ${items.length}'),
            if (detail.isLoading && report == null)
              const Padding(padding: EdgeInsets.all(32), child: Center(child: CircularProgressIndicator()))
            else if (items.isEmpty)
              const _EmptyEvidence()
            else
              GridView.builder(
                shrinkWrap: true,
                physics: const NeverScrollableScrollPhysics(),
                itemCount: items.length,
                gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                  crossAxisCount: 2,
                  mainAxisSpacing: 12,
                  crossAxisSpacing: 12,
                  childAspectRatio: 0.82,
                ),
                itemBuilder: (context, i) => _AttachmentTile(
                  reportId: widget.reportId,
                  attachment: items[i],
                  onOpen: () => _open(items[i]),
                ),
              ),
          ],
        ),
      ),
    );
  }

  void _open(Attachment a) {
    if (!a.isImage) {
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('${a.fileName} · ${a.sizeLabel}')));
      return;
    }
    Navigator.of(context).push(MaterialPageRoute<void>(
      builder: (_) => _PhotoViewer(reportId: widget.reportId, attachment: a),
    ));
  }
}

// ───────────────────────── Pieces ─────────────────────────

class _SectionTitle extends StatelessWidget {
  const _SectionTitle(this.text);
  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.only(left: 2, bottom: 10),
        child: Text(text.toUpperCase(),
            style: const TextStyle(fontSize: 11, letterSpacing: 1.1, fontWeight: FontWeight.w700, color: CrColors.muted)),
      );
}

class _AddTile extends StatelessWidget {
  const _AddTile({required this.icon, required this.title, required this.subtitle, required this.onTap, this.primary = false});
  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;
  final bool primary;

  @override
  Widget build(BuildContext context) {
    final fg = primary ? Colors.white : CrColors.ink;
    return Expanded(
      child: Material(
        color: primary ? CrColors.deep : Colors.white,
        borderRadius: BorderRadius.circular(20),
        child: InkWell(
          borderRadius: BorderRadius.circular(20),
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  width: 42,
                  height: 42,
                  decoration: BoxDecoration(
                    color: primary ? CrColors.deepRaised : CrColors.accentSoft,
                    borderRadius: BorderRadius.circular(13),
                  ),
                  child: Icon(icon, color: primary ? Colors.white : CrColors.accent, size: 22),
                ),
                const SizedBox(height: 14),
                Text(title, style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700, color: fg)),
                const SizedBox(height: 2),
                Text(subtitle, style: TextStyle(fontSize: 12, color: primary ? CrColors.mint : CrColors.muted)),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _UploadRow extends StatelessWidget {
  const _UploadRow({
    required this.job,
    required this.progress,
    required this.stuck,
    required this.online,
    required this.onRetry,
    required this.onDiscard,
  });
  final SyncJob job;
  final double? progress;
  final bool stuck;
  final bool online;
  final VoidCallback onRetry;
  final VoidCallback onDiscard;

  @override
  Widget build(BuildContext context) {
    final path = job.payload['filePath'] as String;
    final status = stuck
        ? (job.lastError ?? 'Could not upload')
        : progress != null
            ? 'Uploading ${(progress! * 100).round()}%'
            : online
                ? (job.nextAttemptAt != null ? 'Retrying shortly' : 'Queued')
                : 'Saved on this phone · uploads when online';

    return Container(
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: stuck ? const Color(0xFFE8C9C5) : CrColors.divider),
      ),
      child: Row(
        children: [
          ClipRRect(
            borderRadius: BorderRadius.circular(12),
            child: SizedBox(
              width: 48,
              height: 48,
              child: Image.file(File(path), fit: BoxFit.cover, cacheWidth: 150,
                  errorBuilder: (_, _, _) => Container(color: CrColors.field)),
            ),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(job.title, style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600)),
                const SizedBox(height: 4),
                Text(status,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: TextStyle(fontSize: 12, color: stuck ? CrColors.danger : CrColors.muted)),
                if (progress != null && !stuck) ...[
                  const SizedBox(height: 6),
                  ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: LinearProgressIndicator(
                      value: progress,
                      minHeight: 5,
                      backgroundColor: CrColors.field,
                      color: CrColors.accent,
                    ),
                  ),
                ],
              ],
            ),
          ),
          if (stuck)
            IconButton(tooltip: 'Retry', onPressed: onRetry, icon: const Icon(Icons.refresh_rounded, color: CrColors.accent)),
          IconButton(
            tooltip: 'Remove',
            onPressed: onDiscard,
            icon: const Icon(Icons.close_rounded, color: CrColors.muted),
          ),
        ],
      ),
    );
  }
}

class _AttachmentTile extends ConsumerWidget {
  const _AttachmentTile({required this.reportId, required this.attachment, required this.onOpen});
  final String reportId;
  final Attachment attachment;
  final VoidCallback onOpen;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final a = attachment;
    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(18),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onOpen,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Expanded(
              child: Stack(
                fit: StackFit.expand,
                children: [
                  if (a.isImage)
                    _Thumb(reportId: reportId, attachmentId: a.id)
                  else
                    Container(
                      color: CrColors.field,
                      child: const Icon(Icons.picture_as_pdf_outlined, size: 40, color: CrColors.muted),
                    ),
                  Positioned(
                    left: 8,
                    top: 8,
                    child: Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                      decoration: BoxDecoration(color: a.review.background, borderRadius: BorderRadius.circular(8)),
                      child: Text(a.review.label,
                          style: TextStyle(fontSize: 11, fontWeight: FontWeight.w700, color: a.review.color)),
                    ),
                  ),
                ],
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 10, 12, 12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(a.categoryLabel,
                      maxLines: 1, overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w700)),
                  const SizedBox(height: 2),
                  Text(
                    [a.sizeLabel, if (a.createdAt != null) relativeTime(a.createdAt!)].join(' · '),
                    style: const TextStyle(fontSize: 11, color: CrColors.muted),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Thumb extends ConsumerWidget {
  const _Thumb({required this.reportId, required this.attachmentId});
  final String reportId;
  final String attachmentId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final bytes = ref.watch(attachmentBytesProvider((reportId: reportId, attachmentId: attachmentId)));
    return bytes.when(
      loading: () => Container(color: CrColors.field),
      error: (_, _) => Container(
        color: CrColors.field,
        child: const Icon(Icons.broken_image_outlined, color: CrColors.muted),
      ),
      data: (b) => Image.memory(b, fit: BoxFit.cover, cacheWidth: 600, gaplessPlayback: true),
    );
  }
}

class _EmptyEvidence extends StatelessWidget {
  const _EmptyEvidence();

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 32, horizontal: 24),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: CrColors.divider),
      ),
      child: const Column(
        children: [
          Icon(Icons.photo_outlined, size: 36, color: CrColors.accent),
          SizedBox(height: 10),
          Text('No evidence yet', style: TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
          SizedBox(height: 4),
          Text('Photos of the vehicles and the scene help reviewers verify the report.',
              textAlign: TextAlign.center, style: TextStyle(fontSize: 13, color: CrColors.muted)),
        ],
      ),
    );
  }
}

class _CategorySheet extends StatelessWidget {
  const _CategorySheet();

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(20, 0, 20, 12),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const Text('What is this?', style: TextStyle(fontSize: 19, fontWeight: FontWeight.w700)),
            const SizedBox(height: 14),
            for (final c in EvidenceCategory.values) ...[
              Material(
                color: CrColors.field,
                borderRadius: BorderRadius.circular(16),
                child: InkWell(
                  borderRadius: BorderRadius.circular(16),
                  onTap: () => Navigator.pop(context, c),
                  child: Padding(
                    padding: const EdgeInsets.all(12),
                    child: Row(
                      children: [
                        Container(
                          width: 40,
                          height: 40,
                          decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(12)),
                          child: Icon(c.icon, color: CrColors.accent, size: 20),
                        ),
                        const SizedBox(width: 12),
                        Expanded(child: Text(c.label, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600))),
                        const Icon(Icons.chevron_right_rounded, color: CrColors.muted),
                      ],
                    ),
                  ),
                ),
              ),
              const SizedBox(height: 8),
            ],
          ],
        ),
      ),
    );
  }
}

class _PhotoViewer extends ConsumerWidget {
  const _PhotoViewer({required this.reportId, required this.attachment});
  final String reportId;
  final Attachment attachment;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final a = attachment;
    final bytes = ref.watch(attachmentBytesProvider((reportId: reportId, attachmentId: a.id)));
    return Scaffold(
      backgroundColor: Colors.black,
      appBar: AppBar(
        foregroundColor: Colors.white,
        title: Text(a.categoryLabel, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600)),
      ),
      body: Column(
        children: [
          Expanded(
            child: bytes.when(
              loading: () => const Center(child: CircularProgressIndicator(color: Colors.white)),
              error: (e, _) => Center(child: Text(e.toString(), style: const TextStyle(color: Colors.white70))),
              data: (b) => InteractiveViewer(maxScale: 5, child: Center(child: Image.memory(b))),
            ),
          ),
          if (a.review == ReviewState.rejected && a.rejectionReason != null)
            Container(
              width: double.infinity,
              color: CrColors.danger,
              padding: const EdgeInsets.all(14),
              child: SafeArea(
                top: false,
                child: Text('Rejected: ${a.rejectionReason}', style: const TextStyle(color: Colors.white)),
              ),
            ),
        ],
      ),
    );
  }
}

/// Small paperclip button with a count, used in the capture top bar.
class EvidenceButton extends StatelessWidget {
  const EvidenceButton({super.key, required this.count, required this.onTap});
  final int count;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: CrColors.accentSoft,
      borderRadius: BorderRadius.circular(14),
      child: InkWell(
        borderRadius: BorderRadius.circular(14),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.attach_file_rounded, size: 18, color: CrColors.accent, semanticLabel: 'Evidence'),
              const SizedBox(width: 4),
              Text('$count', style: const TextStyle(fontWeight: FontWeight.w700, color: CrColors.accent)),
            ],
          ),
        ),
      ),
    );
  }
}

/// Count of evidence files (signatures excluded) on a report.
int evidenceCount(ReportDetail r) => r.attachments.where((a) => !a.isSignature && !a.isSketch).length;
