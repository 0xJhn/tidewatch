import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { RadarView, StageSignal } from '../app/core/models';
import { FeedStatus, RadarFeed } from '../app/core/radar/radar-feed';
import { signalsUntil, viewAt } from './demo-radar';

const EVERY_MS = 4000;

@Injectable()
export class MockRadarFeed extends RadarFeed {
  private readonly state = signal<FeedStatus>('connecting');
  private readonly updates = new Subject<RadarView>();
  private readonly raised = new Subject<StageSignal>();
  private readonly destroyed = inject(DestroyRef);
  private known = 0;

  readonly status = this.state.asReadonly();
  readonly radarUpdated$ = this.updates.asObservable();
  readonly signalRaised$ = this.raised.asObservable();

  start(): void {
    this.known = signalsUntil(Date.now()).length;
    this.state.set('live');
    const timer = setInterval(() => this.tick(), EVERY_MS);
    this.destroyed.onDestroy(() => clearInterval(timer));
  }

  private tick(): void {
    this.updates.next(viewAt(Date.now(), true));
    const signals = signalsUntil(Date.now());
    signals.slice(0, signals.length - this.known).forEach((signal) => this.raised.next(signal));
    this.known = signals.length;
  }
}
