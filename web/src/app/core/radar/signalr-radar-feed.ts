import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { RadarView, StageSignal } from '../models';
import { FeedStatus, RadarFeed } from './radar-feed';

const MAX_DELAY_MS = 30_000;

/** 1, 2, 4 … 30 seconds, forever: the gateway may be down for a while on a dev PC. */
export function retryDelay(attempt: number): number {
  return Math.min(1000 * 2 ** attempt, MAX_DELAY_MS);
}

@Injectable()
export class SignalrRadarFeed extends RadarFeed {
  private readonly state = signal<FeedStatus>('connecting');
  private readonly updates = new Subject<RadarView>();
  private readonly raised = new Subject<StageSignal>();
  private hub?: HubConnection;
  private retry?: ReturnType<typeof setTimeout>;
  private stopped = false;

  readonly status = this.state.asReadonly();
  readonly radarUpdated$ = this.updates.asObservable();
  readonly signalRaised$ = this.raised.asObservable();

  constructor() {
    super();
    inject(DestroyRef).onDestroy(() => {
      this.stopped = true;
      clearTimeout(this.retry);
      void this.hub?.stop();
    });
  }

  start(): void {
    void this.connect(0);
  }

  private async connect(attempt: number): Promise<void> {
    try {
      this.hub ??= await this.buildHub();
      await this.hub.start();
      this.state.set('live');
    } catch {
      if (this.stopped) return;
      this.state.set('reconnecting');
      this.retry = setTimeout(() => void this.connect(attempt + 1), retryDelay(attempt));
    }
  }

  private async buildHub(): Promise<HubConnection> {
    const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr');
    const hub = new HubConnectionBuilder()
      .withUrl('/hubs/radar')
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (context) => retryDelay(context.previousRetryCount),
      })
      .configureLogging(LogLevel.None)
      .build();
    hub.on('radarUpdated', (view: RadarView) => this.updates.next(view));
    hub.on('signalRaised', (raised: StageSignal) => this.raised.next(raised));
    hub.onreconnecting(() => this.state.set('reconnecting'));
    hub.onreconnected(() => this.state.set('live'));
    return hub;
  }
}
