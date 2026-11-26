/** Converts between the CR1 form's split inputs (day / month / year boxes, two address lines) and API values. */

export function toInt(value: string): number | null {
  const n = parseInt(value, 10);
  return Number.isFinite(n) ? n : null;
}

export function splitDate(iso: string | null | undefined): [string, string, string] {
  const [y = '', m = '', d = ''] = String(iso ?? '').slice(0, 10).split('-');
  return [y, m, d];
}

export function joinDate(y: string, m: string, d: string): string | null {
  if (!y || !m || !d) return null;
  return `${y.padStart(4, '20')}-${m.padStart(2, '0')}-${d.padStart(2, '0')}`;
}

/** The form has two lines where the API keeps one text field; lines are joined with a newline. */
export function joinLines(...lines: string[]): string | null {
  const text = lines.map(l => l.trim()).filter(Boolean).join('\n');
  return text || null;
}

export function splitLines(value: string | null | undefined): [string, string] {
  const [first = '', ...rest] = String(value ?? '').split('\n');
  return [first, rest.join(' ')];
}
