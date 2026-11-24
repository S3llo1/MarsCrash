const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

String _two(int n) => n.toString().padLeft(2, '0');

/// 23 Nov 2026
String formatDate(DateTime d) {
  final l = d.toLocal();
  return '${l.day} ${_months[l.month - 1]} ${l.year}';
}

/// 23 Nov 2026 14:05
String formatDateTime(DateTime d) {
  final l = d.toLocal();
  return '${formatDate(l)} ${_two(l.hour)}:${_two(l.minute)}';
}

/// Just now, 5m ago, 3h ago, 2d ago, or the date.
String relativeTime(DateTime d) {
  final diff = DateTime.now().difference(d.toLocal());
  if (diff.inMinutes < 1) return 'Just now';
  if (diff.inHours < 1) return '${diff.inMinutes}m ago';
  if (diff.inDays < 1) return '${diff.inHours}h ago';
  if (diff.inDays < 7) return '${diff.inDays}d ago';
  return formatDate(d);
}

/// Expires in 5h, Expires in 2d, Expired.
String expiresIn(DateTime d) {
  final left = d.toLocal().difference(DateTime.now());
  if (left.isNegative) return 'Expired';
  if (left.inHours < 1) return 'Expires in ${left.inMinutes}m';
  if (left.inDays < 1) return 'Expires in ${left.inHours}h';
  return 'Expires in ${left.inDays}d';
}

String greeting() {
  final h = DateTime.now().hour;
  if (h < 4 || h >= 17) return 'Good evening';
  if (h < 12) return 'Good morning';
  return 'Good afternoon';
}
