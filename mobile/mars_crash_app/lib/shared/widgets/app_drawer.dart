import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/theme.dart';
import '../../features/auth/auth_controller.dart';
import '../../features/auth/auth_models.dart';
import '../../features/auth/auth_repository.dart';
import '../../features/scan/disc_info.dart';
import '../../features/sync/sync_controller.dart';
import '../format.dart';

/// Profile-first side drawer: identity card on top, grouped menus, sign out at the bottom.
class AppDrawer extends ConsumerStatefulWidget {
  const AppDrawer({super.key});

  @override
  ConsumerState<AppDrawer> createState() => _AppDrawerState();
}

class _AppDrawerState extends ConsumerState<AppDrawer> {
  bool _showId = false;

  // The drawer closes before navigating, so grab router/messenger first.
  void _soon(String what) {
    final messenger = ScaffoldMessenger.of(context);
    Navigator.pop(context);
    messenger.showSnackBar(SnackBar(content: Text('$what is coming to the app soon')));
  }

  void _go(String route) {
    final router = GoRouter.of(context);
    Navigator.pop(context);
    router.push(route);
  }

  Future<void> _scanDisc() async {
    final router = GoRouter.of(context);
    Navigator.pop(context);
    final disc = await router.push<DiscInfo>('/scan');
    if (disc != null) router.push('/reports/new', extra: disc);
  }

  Future<void> _confirmSignOut() async {
    final queued = ref.read(syncProvider).jobs.length;
    final yes = await showModalBottomSheet<bool>(
      context: context,
      builder: (ctx) => _SignOutSheet(unsynced: queued),
    );
    if (yes == true && mounted) {
      await ref.read(syncProvider.notifier).clearAll(); // nothing of this user stays on the phone
      await ref.read(authProvider.notifier).logout();
    }
  }

  @override
  Widget build(BuildContext context) {
    final user = ref.watch(authProvider).user;
    final scope = ref.watch(meScopeProvider).value;
    final sync = ref.watch(syncProvider);
    final syncSubtitle = sync.stuck.isNotEmpty
        ? '${sync.stuck.length} need attention'
        : sync.jobs.isNotEmpty
            ? '${sync.jobs.length} waiting to upload'
            : sync.lastSyncedAt == null
                ? 'Up to date'
                : 'Synced ${relativeTime(sync.lastSyncedAt!).toLowerCase()}';
    final width = MediaQuery.sizeOf(context).width;

    return Drawer(
      width: width * 0.88 > 380 ? 380 : width * 0.88,
      backgroundColor: CrColors.surface,
      shape: const RoundedRectangleBorder(borderRadius: BorderRadius.horizontal(left: Radius.circular(28))),
      clipBehavior: Clip.antiAlias,
      child: Column(
        children: [
          _ProfileHeader(
            user: user,
            scope: scope,
            showId: _showId,
            onToggleId: () => setState(() => _showId = !_showId),
          ),
          Expanded(
            child: ListView(
              padding: const EdgeInsets.fromLTRB(16, 18, 16, 16),
              children: [
                _Group(
                  title: 'Reports',
                  items: [
                    _Item(icon: Icons.description_outlined, title: 'My reports', subtitle: 'Drafts and submitted', onTap: () => Navigator.pop(context)),
                    _Item(icon: Icons.add_circle_outline_rounded, title: 'New report', subtitle: 'Start a CR1 at the scene', onTap: () => _go('/reports/new')),
                    _Item(icon: Icons.qr_code_scanner_rounded, title: 'Scan licence disc', subtitle: 'Start a report from a vehicle', onTap: _scanDisc),
                    _Item(icon: Icons.cloud_sync_outlined, title: 'Sync', subtitle: syncSubtitle, onTap: () => _go('/sync')),
                  ],
                ),
                if (user?.isOfficer ?? false)
                  _Group(
                    title: 'Officer tools',
                    items: [
                      _Item(icon: Icons.fact_check_outlined, title: 'Uploads to review', soon: true, onTap: () => _soon('Upload review')),
                      _Item(icon: Icons.swap_horiz_rounded, title: 'Station transfers', subtitle: 'Rule 28', soon: true, onTap: () => _soon('Station transfers')),
                      _Item(icon: Icons.monitor_heart_outlined, title: 'Fatal updates', subtitle: 'Rule 29 · within 30 days', soon: true, onTap: () => _soon('Fatal updates')),
                      _Item(icon: Icons.insights_rounded, title: 'Analytics', soon: true, onTap: () => _soon('Analytics')),
                    ],
                  ),
                _Group(
                  title: 'Help',
                  items: [
                    _Item(icon: Icons.menu_book_outlined, title: 'CR1 rules guide', soon: true, onTap: () => _soon('The CR1 rules guide')),
                    _Item(
                      icon: Icons.verified_user_outlined,
                      title: 'Privacy',
                      subtitle: 'Your data is handled under POPIA',
                      onTap: () => Navigator.pop(context),
                      trailing: const SizedBox.shrink(),
                    ),
                  ],
                ),
                const SizedBox(height: 6),
                _SignOutButton(onTap: _confirmSignOut),
                const SizedBox(height: 14),
                const Center(
                  child: Text('MARS · CR1 Crash Report System',
                      style: TextStyle(fontSize: 12, color: CrColors.muted)),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

// ───────────────────────── Profile header ─────────────────────────

class _ProfileHeader extends StatelessWidget {
  const _ProfileHeader({required this.user, required this.scope, required this.showId, required this.onToggleId});
  final AuthUser? user;
  final String? scope;
  final bool showId;
  final VoidCallback onToggleId;

  @override
  Widget build(BuildContext context) {
    final u = user;
    final id = u?.idNumber ?? '';
    final maskedId = id.length > 4 ? '•••• •••• ${id.substring(id.length - 4)}' : id;
    final shownId = showId && id.length == 13
        ? '${id.substring(0, 6)} ${id.substring(6, 10)} ${id.substring(10)}'
        : (showId ? id : maskedId);

    return Container(
      width: double.infinity,
      decoration: const BoxDecoration(
        color: CrColors.deep,
        borderRadius: BorderRadius.only(bottomLeft: Radius.circular(28)),
      ),
      clipBehavior: Clip.antiAlias,
      child: Stack(
        children: [
          Positioned(right: -60, top: -50, child: _Ring(size: 200)),
          Positioned(left: -40, bottom: -70, child: _Ring(size: 160)),
          SafeArea(
            bottom: false,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(20, 12, 12, 20),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      const Text('Profile',
                          style: TextStyle(color: CrColors.mint, fontSize: 13, fontWeight: FontWeight.w600)),
                      const Spacer(),
                      IconButton(
                        tooltip: 'Close menu',
                        onPressed: () => Navigator.pop(context),
                        icon: const Icon(Icons.close_rounded, color: Colors.white),
                      ),
                    ],
                  ),
                  const SizedBox(height: 4),
                  Row(
                    children: [
                      Stack(
                        clipBehavior: Clip.none,
                        children: [
                          Container(
                            padding: const EdgeInsets.all(3),
                            decoration: BoxDecoration(
                              shape: BoxShape.circle,
                              border: Border.all(color: CrColors.scanGreen.withValues(alpha: 0.6), width: 2),
                            ),
                            child: CircleAvatar(
                              radius: 32,
                              backgroundColor: Colors.white,
                              child: Text(
                                (u?.initials.isNotEmpty ?? false) ? u!.initials : '?',
                                style: mono(size: 22, color: CrColors.deep),
                              ),
                            ),
                          ),
                          if (u?.isOfficer ?? false)
                            Positioned(
                              right: -2,
                              bottom: -2,
                              child: Container(
                                padding: const EdgeInsets.all(3),
                                decoration: const BoxDecoration(color: CrColors.deep, shape: BoxShape.circle),
                                child: const CircleAvatar(
                                  radius: 10,
                                  backgroundColor: CrColors.scanGreen,
                                  child: Icon(Icons.verified_rounded, size: 14, color: CrColors.deep),
                                ),
                              ),
                            ),
                        ],
                      ),
                      const SizedBox(width: 16),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(u?.displayName ?? '',
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: const TextStyle(color: Colors.white, fontSize: 20, fontWeight: FontWeight.w700)),
                            const SizedBox(height: 2),
                            Text(u?.email ?? '',
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: const TextStyle(color: CrColors.mint, fontSize: 13)),
                          ],
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 14),
                  Wrap(
                    spacing: 6,
                    runSpacing: 6,
                    children: [
                      for (final role in u?.roles ?? const <String>[]) _Chip(text: role),
                      if (scope != null) _Chip(text: scope!, icon: Icons.location_on_outlined),
                    ],
                  ),
                  const SizedBox(height: 16),
                  // ID strip, like a card number: masked until tapped
                  Material(
                    color: Colors.white.withValues(alpha: 0.08),
                    borderRadius: BorderRadius.circular(16),
                    child: InkWell(
                      borderRadius: BorderRadius.circular(16),
                      onTap: onToggleId,
                      child: Padding(
                        padding: const EdgeInsets.fromLTRB(14, 10, 8, 10),
                        child: Row(
                          children: [
                            const Icon(Icons.badge_outlined, color: CrColors.mint, size: 20),
                            const SizedBox(width: 10),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text('ID number', style: TextStyle(color: Colors.white60, fontSize: 11)),
                                  const SizedBox(height: 1),
                                  Text(shownId,
                                      style: mono(size: 16, weight: FontWeight.w600, color: Colors.white)
                                          .copyWith(letterSpacing: 1.2)),
                                ],
                              ),
                            ),
                            Icon(showId ? Icons.visibility_off_outlined : Icons.visibility_outlined,
                                color: Colors.white70, size: 20, semanticLabel: showId ? 'Hide ID' : 'Show ID'),
                            const SizedBox(width: 6),
                          ],
                        ),
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _Ring extends StatelessWidget {
  const _Ring({required this.size});
  final double size;

  @override
  Widget build(BuildContext context) => IgnorePointer(
        child: Container(
          width: size,
          height: size,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            border: Border.all(color: Colors.white.withValues(alpha: 0.06), width: 16),
          ),
        ),
      );
}

class _Chip extends StatelessWidget {
  const _Chip({required this.text, this.icon});
  final String text;
  final IconData? icon;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
        decoration: BoxDecoration(
          color: Colors.white.withValues(alpha: 0.12),
          borderRadius: BorderRadius.circular(20),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (icon != null) ...[Icon(icon, size: 13, color: Colors.white), const SizedBox(width: 4)],
            Text(text, style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w600)),
          ],
        ),
      );
}

// ───────────────────────── Menu groups ─────────────────────────

class _Group extends StatelessWidget {
  const _Group({required this.title, required this.items});
  final String title;
  final List<_Item> items;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 18),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Padding(
            padding: const EdgeInsets.only(left: 6, bottom: 8),
            child: Text(title.toUpperCase(),
                style: const TextStyle(fontSize: 11, letterSpacing: 1.1, fontWeight: FontWeight.w700, color: CrColors.muted)),
          ),
          Container(
            decoration: BoxDecoration(
              color: Colors.white,
              borderRadius: BorderRadius.circular(20),
              border: Border.all(color: CrColors.divider),
            ),
            clipBehavior: Clip.antiAlias,
            child: Column(
              children: [
                for (var i = 0; i < items.length; i++) ...[
                  if (i > 0) const Divider(height: 1, indent: 66, color: CrColors.divider),
                  items[i],
                ],
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _Item extends StatelessWidget {
  const _Item({
    required this.icon,
    required this.title,
    required this.onTap,
    this.subtitle,
    this.soon = false,
    this.trailing,
  });
  final IconData icon;
  final String title;
  final String? subtitle;
  final bool soon;
  final VoidCallback onTap;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(12, 12, 12, 12),
        child: Row(
          children: [
            Container(
              width: 42,
              height: 42,
              decoration: BoxDecoration(
                color: soon ? CrColors.field : CrColors.accentSoft,
                borderRadius: BorderRadius.circular(13),
              ),
              child: Icon(icon, size: 21, color: soon ? CrColors.muted : CrColors.accent),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(title, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600)),
                  if (subtitle != null) ...[
                    const SizedBox(height: 1),
                    Text(subtitle!, style: const TextStyle(fontSize: 12, color: CrColors.muted)),
                  ],
                ],
              ),
            ),
            trailing ??
                (soon
                    ? Container(
                        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                        decoration: BoxDecoration(color: CrColors.amberSoft, borderRadius: BorderRadius.circular(8)),
                        child: const Text('Soon',
                            style: TextStyle(fontSize: 11, fontWeight: FontWeight.w700, color: CrColors.amberInk)),
                      )
                    : const Icon(Icons.chevron_right_rounded, color: CrColors.muted)),
          ],
        ),
      ),
    );
  }
}

class _SignOutButton extends StatelessWidget {
  const _SignOutButton({required this.onTap});
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: const Color(0xFFFBEDEB),
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: const SizedBox(
          height: 54,
          child: Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(Icons.logout_rounded, color: CrColors.danger, size: 20),
              SizedBox(width: 8),
              Text('Sign out', style: TextStyle(color: CrColors.danger, fontSize: 15, fontWeight: FontWeight.w700)),
            ],
          ),
        ),
      ),
    );
  }
}

class _SignOutSheet extends StatelessWidget {
  const _SignOutSheet({required this.unsynced});
  final int unsynced;

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(24, 0, 24, 16),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: 56,
              height: 56,
              decoration: const BoxDecoration(color: Color(0xFFFBEDEB), shape: BoxShape.circle),
              child: const Icon(Icons.logout_rounded, color: CrColors.danger, size: 26),
            ),
            const SizedBox(height: 14),
            const Text('Sign out of MARS?', style: TextStyle(fontSize: 19, fontWeight: FontWeight.w700)),
            const SizedBox(height: 6),
            Text(
              unsynced > 0
                  ? '$unsynced ${unsynced == 1 ? 'change has' : 'changes have'} not synced yet and will be lost. '
                      'Get signal and let them sync first if you can.'
                  : 'You will need your password to sign in again.',
              textAlign: TextAlign.center,
              style: TextStyle(color: unsynced > 0 ? CrColors.danger : CrColors.muted, height: 1.4),
            ),
            const SizedBox(height: 22),
            Row(
              children: [
                Expanded(
                  child: OutlinedButton(
                    onPressed: () => Navigator.pop(context, false),
                    child: const Text('Stay signed in'),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: FilledButton(
                    style: FilledButton.styleFrom(backgroundColor: CrColors.danger),
                    onPressed: () => Navigator.pop(context, true),
                    child: Text(unsynced > 0 ? 'Sign out anyway' : 'Sign out'),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

/// "National scope", "Station scope"… from /api/auth/me. Null for citizens.
final meScopeProvider = FutureProvider.autoDispose<String?>((ref) async {
  final me = await ref.watch(authRepositoryProvider).me();
  final level = me['scopeLevel'] as String?;
  return level == null ? null : '$level scope';
});
