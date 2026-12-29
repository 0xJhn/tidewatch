import { Signal } from '@angular/core';
import { Observable } from 'rxjs';
import { RadarView, StageSignal } from '../models';

export type FeedStatus = 'connecting' | 'live' | 'reconnecting';

/** Pushes radar changes. SignalR in the real app, a simulation in demo mode, a fake in tests. */
export abstract class RadarFeed {
  abstract readonly status: Signal<FeedStatus>;
  abstract readonly radarUpdated$: Observable<RadarView>;
  abstract readonly signalRaised$: Observable<StageSignal>;
  abstract start(): void;
}
