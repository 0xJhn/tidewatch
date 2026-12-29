import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { RadarApi } from '../../core/api/radar-api';
import { Clock } from '../../core/clock';
import { StageSignal } from '../../core/models';
import { RadarStore } from '../../core/radar/radar-store';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { clockTime, dayAndTime, duration } from '../../shared/format/format';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { Delta } from '../../shared/ui/delta';
import { Notice } from '../../shared/ui/notice';
import { Pager } from '../../shared/ui/pager';
import { STAGE_ORDER } from '../../shared/format/stage';
import { StageBadge } from '../../shared/ui/stage-badge';

/** The most the API gives at once, so sorting covers as much as possible. */
const TAKE = 200;
const USUAL_HORIZONS = [1, 24];
const HOUR_MS = 3_600_000;

const COLUMNS = {
  at: (item) => moment(item.at),
  theme: (item) => item.themeName,
  change: (item) => -STAGE_ORDER.indexOf(item.to),
} satisfies Columns<StageSignal>;

@Component({
  selector: 'tw-signals-page',
  imports: [AgoPipe, Delta, Notice, Pager, RouterLink, SortHeader, StageBadge],
  templateUrl: './signals-page.html',
  styleUrl: './signals-page.scss',
})
export class SignalsPage {
  private readonly api = inject(RadarApi);
  private readonly store = inject(RadarStore);
  private readonly clock = inject(Clock);

  protected readonly take = TAKE;
  protected readonly skip = signal(0);
  protected readonly clockTime = clockTime;
  protected readonly dayAndTime = dayAndTime;
  protected readonly resource = rxResource({
    params: () => ({ skip: this.skip(), tick: this.store.live()?.asOf }),
    stream: ({ params }) => this.api.signals(params.skip, TAKE),
  });
  protected readonly page = latestValue(this.resource, this.skip);
  protected readonly sorting = new Sorting();
  /** By day, unless sorted by something else: then days would only cut the list to pieces. */
  protected readonly groups = computed(() => {
    const items = this.page()?.items ?? [];
    const order = this.sorting.order();
    if (!order) return groupByDay(items);
    const columns: Columns<StageSignal> = { ...COLUMNS };
    for (const hours of this.horizons()) {
      columns[`after${hours}`] = (item) => this.outcome(item, hours)?.medianPriceChange;
    }
    return [{ day: null, items: sortRows(items, columns, order) }];
  });
  protected readonly horizons = computed(() => {
    const hours = (this.page()?.items ?? []).flatMap((s) => s.outcomes.map((o) => o.horizonHours));
    return [...new Set([...USUAL_HORIZONS, ...hours])].sort((a, b) => a - b);
  });

  constructor() {
    this.store.markSignalsSeen();
  }

  protected outcome(item: StageSignal, hours: number) {
    return item.outcomes.find((outcome) => outcome.horizonHours === hours);
  }

  protected missing(item: StageSignal, hours: number): string {
    return whyNoOutcome(item, hours, this.clock.now());
  }
}

/** Only rising stages predict something, so only those get graded. */
export function whyNoOutcome(item: StageSignal, hours: number, now: number): string {
  if (item.to !== 'Early' && item.to !== 'Heating') return '–';
  const left = Date.parse(item.at) + hours * HOUR_MS - now;
  return left > 0 ? `In ${duration(left)}` : 'No result';
}

export function groupByDay(items: StageSignal[]): { day: string; items: StageSignal[] }[] {
  const days = new Map<string, StageSignal[]>();
  for (const item of items) {
    const day = new Date(item.at).toLocaleDateString('en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
    });
    days.set(day, [...(days.get(day) ?? []), item]);
  }
  return [...days].map(([day, list]) => ({ day, items: list }));
}
