import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../../shared/format.dart';
import '../../shared/widgets/status_pill.dart';
import 'report_models.dart';
import 'reports_repository.dart';

/// Find a report by MARS ID or paper book number.
class SearchScreen extends ConsumerStatefulWidget {
  const SearchScreen({super.key});

  @override
  ConsumerState<SearchScreen> createState() => _SearchScreenState();
}

class _SearchScreenState extends ConsumerState<SearchScreen> {
  final _ctrl = TextEditingController();
  String _query = '';

  @override
  void dispose() {
    _ctrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final reports = ref.watch(reportsProvider).value ?? const <CrashReportSummary>[];
    final results = _query.isEmpty
        ? const <CrashReportSummary>[]
        : (reports.where((r) => r.matches(_query)).toList()..sort((a, b) => b.updatedAt.compareTo(a.updatedAt)));

    return Scaffold(
      body: SafeArea(
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(12, 10, 20, 8),
              child: Row(
                children: [
                  IconButton(
                    tooltip: 'Back',
                    onPressed: () => context.pop(),
                    icon: const Icon(Icons.arrow_back_rounded),
                  ),
                  const SizedBox(width: 4),
                  Expanded(
                    child: TextField(
                      controller: _ctrl,
                      autofocus: true,
                      textCapitalization: TextCapitalization.characters,
                      textInputAction: TextInputAction.search,
                      onChanged: (v) => setState(() => _query = v.trim()),
                      decoration: InputDecoration(
                        hintText: 'MARS ID or book number',
                        fillColor: Colors.white,
                        prefixIcon: const Icon(Icons.search_rounded),
                        suffixIcon: _query.isEmpty
                            ? null
                            : IconButton(
                                tooltip: 'Clear',
                                onPressed: () => setState(() {
                                  _ctrl.clear();
                                  _query = '';
                                }),
                                icon: const Icon(Icons.close_rounded),
                              ),
                      ),
                    ),
                  ),
                ],
              ),
            ),
            Expanded(
              child: _query.isEmpty
                  ? const _Hint(icon: Icons.manage_search_rounded, text: 'Type part of a MARS ID (e.g. 000003)\nor a paper book number.')
                  : results.isEmpty
                      ? _Hint(icon: Icons.search_off_rounded, text: 'Nothing matches "$_query".')
                      : ListView.separated(
                          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
                          itemCount: results.length,
                          separatorBuilder: (_, _) => const SizedBox(height: 8),
                          itemBuilder: (context, i) {
                            final r = results[i];
                            return Material(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(16),
                              child: InkWell(
                                borderRadius: BorderRadius.circular(16),
                                onTap: () => context.push(
                                  r.status.isEditable ? '/reports/${r.id}/capture' : '/reports/${r.id}/capture?view=1',
                                ),
                                child: Padding(
                                  padding: const EdgeInsets.all(14),
                                  child: Row(
                                    children: [
                                      Expanded(
                                        child: Column(
                                          crossAxisAlignment: CrossAxisAlignment.start,
                                          children: [
                                            Text(r.displayId, style: mono(size: 15)),
                                            const SizedBox(height: 2),
                                            Text(
                                              [
                                                if (r.paperBookBarcode?.isNotEmpty == true) 'Book ${r.paperBookBarcode}',
                                                'Updated ${relativeTime(r.updatedAt).toLowerCase()}',
                                              ].join(' · '),
                                              style: const TextStyle(fontSize: 12, color: CrColors.muted),
                                            ),
                                          ],
                                        ),
                                      ),
                                      StatusPill(r.status),
                                    ],
                                  ),
                                ),
                              ),
                            );
                          },
                        ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Hint extends StatelessWidget {
  const _Hint({required this.icon, required this.text});
  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) => Center(
        child: Padding(
          padding: const EdgeInsets.all(40),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(icon, size: 40, color: CrColors.muted),
              const SizedBox(height: 12),
              Text(text, textAlign: TextAlign.center, style: const TextStyle(color: CrColors.muted, height: 1.4)),
            ],
          ),
        ),
      );
}
