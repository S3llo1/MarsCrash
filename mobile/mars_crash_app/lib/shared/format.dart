const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

String _two(int n) => n.toString().padLeft(2, '0');

/// 23 Nov 2026 14:05 (local time)
String formatDateTime(DateTime d) {
  final l = d.toLocal();
  return '${_two(l.day)} ${_months[l.month - 1]} ${l.year} ${_two(l.hour)}:${_two(l.minute)}';
}
