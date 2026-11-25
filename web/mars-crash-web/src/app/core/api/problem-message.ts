/**
 * Turns an HttpErrorResponse carrying RFC 7807 ProblemDetails into one readable message:
 * field errors (400 ValidationProblem) first, then detail, then title.
 */
export function problemMessage(err: unknown, fallback = 'Something went wrong.'): string {
  const body = (err as { error?: unknown })?.error as
    | { detail?: string; error?: string; title?: string; errors?: Record<string, string[]> }
    | undefined;
  if (body?.errors) return Object.values(body.errors).flat().join('\n');
  return body?.detail ?? body?.error ?? body?.title ?? fallback;
}
