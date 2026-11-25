import { Injectable, effect, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '@env/environment';
import { AuthService } from '@core/auth/auth.service';
import { ReportChangedEvent } from '@core/models/mars-crash.models';

export type RealtimeState = 'offline' | 'connecting' | 'live';

/**
 * Live report updates over SignalR (/hubs/reports). The server only sends changes for reports in the user's
 * jurisdiction. Connects while signed in, reconnects on its own, and reports its state for a "Live" indicator.
 */
@Injectable({ providedIn: 'root' })
export class ReportEventsService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;
  /** Recently seen events: a user in several groups (e.g. national + own reports) receives each one more than once. */
  private readonly seen = new Map<string, number>();

  readonly state = signal<RealtimeState>('offline');
  /** Every ReportChanged event; components subscribe while they are on screen. */
  readonly changes$ = new Subject<ReportChangedEvent>();
  /** Fires after a reconnect, when events may have been missed: refresh lists. */
  readonly resynced$ = new Subject<void>();

  constructor() {
    // Follow the session: connect on sign-in, stop on sign-out.
    effect(() => (this.auth.isAuthenticated() ? void this.start() : void this.stop()));
  }

  private async start(): Promise<void> {
    if (this.connection) return;
    const hubUrl = environment.apiUrl.replace(/\/api\/?$/, '') + '/hubs/reports';
    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl, {
        // Refreshed first when about to expire: reconnects after a long idle would otherwise be refused.
        accessTokenFactory: async () => (await this.auth.freshAccessToken()) ?? '',
        withCredentials: false, // token travels as ?access_token=, no cookies
      })
      .withAutomaticReconnect([0, 2_000, 5_000, 10_000, 30_000])
      .configureLogging(environment.production ? LogLevel.None : LogLevel.Warning)
      .build();

    connection.on('ReportChanged', (e: ReportChangedEvent) => {
      if (this.isRepeat(e)) return;
      this.changes$.next(e);
    });
    connection.onreconnecting(() => this.state.set('connecting'));
    connection.onreconnected(() => { this.state.set('live'); this.resynced$.next(); });
    connection.onclose(() => this.state.set('offline'));
    this.connection = connection;

    try {
      this.state.set('connecting');
      await connection.start();
      this.state.set('live');
    } catch {
      // API down or token expired: the lists still work without live updates; retry on the next sign-in.
      this.state.set('offline');
      this.connection = null;
    }
  }

  private isRepeat(e: ReportChangedEvent): boolean {
    const key = `${e.id}|${e.change}|${e.atUtc}`;
    const now = Date.now();
    for (const [k, at] of this.seen) if (now - at > 30_000) this.seen.delete(k);
    if (this.seen.has(key)) return true;
    this.seen.set(key, now);
    return false;
  }

  private async stop(): Promise<void> {
    const c = this.connection;
    this.connection = null;
    if (c && c.state !== HubConnectionState.Disconnected) await c.stop();
    this.state.set('offline');
  }
}
