import { Component, computed, inject, input, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { RadarApi } from '../../core/api/radar-api';
import { ThemeDetail } from '../../core/models';
import { RadarStore } from '../../core/radar/radar-store';
import { History, HistoryChart } from '../../shared/charts/history-chart';
import { thin } from '../../shared/charts/scale';
import { FormatPipe } from '../../shared/format/format-pipe';
import { usd } from '../../shared/format/format';
import { webUrl } from '../../shared/format/safe-url';
import { STAGES } from '../../shared/format/stage';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { Avatar } from '../../shared/ui/avatar';
import { Delta } from '../../shared/ui/delta';
import { Notice } from '../../shared/ui/notice';
import { StageBadge } from '../../shared/ui/stage-badge';
import { Suspicion } from '../../shared/ui/suspicion';

/** History is recorded every minute; more points than pixels only slow the chart down. */
const MOST_POINTS = 180;

const BARS = { Low: 1, Medium: 2, High: 3 };

const COLUMNS = {
  name: (token) => token.symbol,
  change: (token) => token.priceChangeH1,
  volume: (token) => token.volumeH1,
  suspicion: (token) => BARS[token.suspicion],
} satisfies Columns<ThemeDetail['tokens'][number]>;

@Component({
  selector: 'tw-theme-detail-panel',
  imports: [
    Avatar,
    Delta,
    FormatPipe,
    HistoryChart,
    Notice,
    RouterLink,
    SortHeader,
    StageBadge,
    Suspicion,
  ],
  templateUrl: './theme-detail-panel.html',
  styleUrl: './theme-detail-panel.scss',
  host: { role: 'region', 'aria-label': 'Theme details' },
})
export class ThemeDetailPanel {
  readonly slug = input.required<string>();
  readonly closed = output<void>();
  private readonly api = inject(RadarApi);
  private readonly store = inject(RadarStore);

  protected readonly spans = [6, 24, 72];
  protected readonly hours = signal(24);
  protected readonly usd = usd;
  protected readonly webUrl = webUrl;

  protected readonly resource = rxResource({
    params: () => ({
      slug: this.slug(),
      hours: this.hours(),
      // The view shown decides the moment; when live, each new view also refreshes this panel.
      at: this.store.isRewound() ? (this.store.view()?.asOf ?? null) : null,
      tick: this.store.view()?.asOf,
    }),
    stream: ({ params }) => this.api.theme(params.slug, params.at, params.hours),
  });
  protected readonly detail = latestValue(this.resource, this.slug);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly tokens = computed(() =>
    sortRows(this.detail()?.tokens ?? [], COLUMNS, this.sorting.order()),
  );
  protected readonly meaning = computed(() => {
    const stage = this.detail()?.stage;
    return stage ? STAGES[stage].meaning : '';
  });
  protected readonly history = computed<History>(() => {
    const points = thin(this.detail()?.history ?? [], MOST_POINTS);
    return {
      times: points.map((point) => point.at),
      series: [
        { name: 'Trusted', main: true, values: points.map((point) => point.trustedVolumeH1) },
        { name: 'Raw', main: false, values: points.map((point) => point.rawVolumeH1) },
      ],
      stages: points.map((point) => point.stage),
    };
  });
}
