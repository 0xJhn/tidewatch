import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { EMPTY, Subscription, catchError } from 'rxjs';
import { RadarApi } from '../api/radar-api';
import { VolumeSample } from '../models';
import { RadarStore } from './radar-store';

export interface TidePoint {
  at: number;
  raw: number;
  trusted: number;
}

const toPoint = (sample: VolumeSample): TidePoint => ({
  at: Date.parse(sample.at),
  raw: sample.rawVolumeH1,
  trusted: sample.trustedVolumeH1,
});

/** Total volume over time: what was recorded, plus every live update since. */
@Injectable({ providedIn: 'root' })
export class TideHistory {
  private readonly api = inject(RadarApi);
  private readonly store = inject(RadarStore);
  private readonly known = signal<ReadonlyMap<number, TidePoint>>(new Map());
  private loading?: Subscription;

  readonly points = computed(() => [...this.known().values()].sort((a, b) => a.at - b.at));

  constructor() {
    effect(() => {
      const live = this.store.live();
      if (live) untracked(() => this.add([{ ...live, at: live.asOf }]));
    });
  }

  load(fromMs: number, toMs: number): void {
    this.loading?.unsubscribe();
    this.loading = this.api
      .volume(new Date(fromMs).toISOString(), new Date(toMs).toISOString())
      .pipe(catchError(() => EMPTY))
      .subscribe((samples) => this.add(samples));
  }

  private add(samples: VolumeSample[]): void {
    const added = samples.map(toPoint).map((point) => [point.at, point] as const);
    this.known.update((points) => new Map([...points, ...added]));
  }
}
