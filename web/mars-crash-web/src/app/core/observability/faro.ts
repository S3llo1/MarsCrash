import { ErrorHandler, Injectable } from '@angular/core';
import type { Faro } from '@grafana/faro-web-sdk';
import { environment } from '@env/environment';

/**
 * Grafana Faro (Frontend Observability): browser errors, console warnings / errors, page timings and sessions,
 * sent to the Grafana Cloud stack's Faro collector. Off when environment.faroUrl is empty. The SDK loads on
 * demand, so it adds nothing to the first download when off. Only the user's id is attached — never names,
 * e-mail addresses or ID numbers (POPIA).
 */
let faro: Faro | null = null;
let pendingUserId: string | null = null;

export async function startFaro(): Promise<void> {
  const url = environment.faroUrl?.trim();
  if (!url || faro) return;
  try {
    const sdk = await import('@grafana/faro-web-sdk');
    faro = sdk.initializeFaro({
      url,
      app: { name: 'marscrash-web', version: environment.appVersion, environment: environment.production ? 'production' : 'development' },
      sessionTracking: { enabled: true },
      instrumentations: [...sdk.getWebInstrumentations({ captureConsole: true })],
    });
    if (pendingUserId) faro.api.setUser({ id: pendingUserId });
  } catch (err) {
    // Monitoring must never break the app.
    console.warn('Grafana Faro could not start', err);
  }
}

/** Ties browser events to the signed-in user (id only); null on sign-out. */
export function setFaroUser(userId: string | null): void {
  pendingUserId = userId;
  if (!faro) return;
  if (userId) faro.api.setUser({ id: userId });
  else faro.api.resetUser();
}

/** A test event, to confirm the browser side reaches Grafana (Admin → telemetry check, or the console). */
export function sendFaroTest(testId: string): boolean {
  if (!faro) return false;
  faro.api.pushLog([`Grafana Faro test ${testId}`], { context: { testId } });
  faro.api.pushEvent('telemetry_check', { testId });
  return true;
}

export const faroEnabled = (): boolean => !!faro;

/** Angular catches component errors itself, so they would never reach the browser's error event: forward them. */
@Injectable()
export class FaroErrorHandler implements ErrorHandler {
  handleError(error: unknown): void {
    if (faro) faro.api.pushError(error instanceof Error ? error : new Error(String(error)));
    console.error(error);
  }
}
