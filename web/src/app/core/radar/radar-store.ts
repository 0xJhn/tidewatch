import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  EMPTY,
  Subject,
  catchError,
  debounce,
  exhaustMap,
  finalize,
  interval,
  switchMap,
  timer,
} from 'rxjs';
import { RadarApi } from '../api/radar-api';
import { RadarView, Timeline } from '../models';
import { RadarFeed } from './radar-feed';

export const POLL_MS = 20_000;
export const REWIND_DEBOUNCE_MS = 120;

/** What the radar shows: the newest view, or a recorded one while rewound. */
@Injectable({ providedIn: 'root' })
export class RadarStore {
  private readonly api = inject(RadarApi);
  private readonly feed = inject(RadarFeed);

  private readonly newest = signal<RadarView | null>(null);
  private readonly recorded = signal<RadarView | null>(null);
  private readonly target = signal<string | null>(null);
  private readonly pending = signal(false);
  private readonly failure = signal<unknown>(null);
  private readonly recordedSpan = signal<Timeline | null>(null);
  private readonly unseen = signal(0);
  private readonly refreshes = new Subject<void>();
  private readonly rewinds = new Subject<string | null>();
  private started = false;

  readonly connection = this.feed.status;
  readonly live = this.newest.asReadonly();
  /** The moment being looked at, or null when live. */
  readonly rewoundTo = this.target.asReadonly();
  readonly isRewound = computed(() => this.target() !== null);
  /** True from the moment the scrubber moves until the recorded view arrives. */
  readonly isRewinding = this.pending.asReadonly();
  readonly view = computed(() => {
    if (!this.isRewound()) return this.newest();
    return this.recorded() ?? (this.pending() ? this.newest() : null);
  });
  readonly error = this.failure.asReadonly();
  readonly unseenSignals = this.unseen.asReadonly();

  /** The recorded span, stretched to the newest view as time passes. */
  readonly timeline = computed(() => {
    const span = this.recordedSpan();
    const newest = this.newest();
    if (!span?.from || !span.to) return null;
    const to = newest && newest.asOf > span.to ? newest.asOf : span.to;
    return { from: span.from, to };
  });

  constructor() {
    this.feed.radarUpdated$.pipe(takeUntilDestroyed()).subscribe((view) => this.accept(view));
    this.feed.signalRaised$
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.unseen.update((count) => count + 1));

    this.refreshes
      .pipe(
        exhaustMap(() => this.api.view().pipe(catchError((error) => this.fail(error)))),
        takeUntilDestroyed(),
      )
      .subscribe((view) => this.accept(view));

    this.rewinds
      .pipe(
        debounce((at) => timer(at === null ? 0 : REWIND_DEBOUNCE_MS)),
        switchMap((at) =>
          at === null
            ? EMPTY
            : this.api.view(at).pipe(
                catchError((error) => this.fail(error)),
                finalize(() => this.pending.set(false)),
              ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((view) => {
        this.failure.set(null);
        this.pending.set(false);
        this.recorded.set(view);
      });

    interval(POLL_MS)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        if (this.started && this.connection() !== 'live') this.refresh();
      });

    // Updates pushed while the connection was down are gone, so ask for the current view.
    effect(() => {
      if (this.connection() === 'live') untracked(() => this.started && this.refresh());
    });
  }

  start(): void {
    if (this.started) return;
    this.started = true;
    this.feed.start();
    this.refresh();
  }

  refresh(): void {
    this.refreshes.next();
    if (!this.recordedSpan()?.from) {
      this.api
        .timeline()
        .pipe(catchError(() => EMPTY))
        .subscribe((span) => this.recordedSpan.set(span));
    }
  }

  rewind(at: string): void {
    this.target.set(at);
    this.pending.set(true);
    this.rewinds.next(at);
  }

  backToLive(): void {
    this.target.set(null);
    this.recorded.set(null);
    this.pending.set(false);
    this.failure.set(null);
    this.rewinds.next(null);
  }

  markSignalsSeen(): void {
    this.unseen.set(0);
  }

  private accept(view: RadarView): void {
    this.failure.set(null);
    const newest = this.newest();
    if (!newest || view.asOf >= newest.asOf) this.newest.set(view);
  }

  private fail(error: unknown) {
    this.failure.set(error);
    return EMPTY;
  }
}
