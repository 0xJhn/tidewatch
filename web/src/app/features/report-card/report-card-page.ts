import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RadarApi } from '../../core/api/radar-api';
import { RadarStore } from '../../core/radar/radar-store';
import { share } from '../../shared/format/format';
import { latestValue } from '../../shared/latest-value';
import { Delta } from '../../shared/ui/delta';
import { Notice } from '../../shared/ui/notice';
import { AlertScorecard } from './alert-scorecard';
import { ENOUGH, judge, likelyRange, toShare } from './verdict';

@Component({
  selector: 'tw-report-card-page',
  imports: [AlertScorecard, Delta, Notice],
  templateUrl: './report-card-page.html',
  styleUrl: './report-card-page.scss',
})
export class ReportCardPage {
  private readonly api = inject(RadarApi);
  private readonly store = inject(RadarStore);

  protected readonly share = share;
  protected readonly enough = ENOUGH;
  protected readonly resource = rxResource({
    params: () => ({ tick: this.store.live()?.asOf }),
    stream: () => this.api.reportCard(),
  });
  protected readonly card = latestValue(this.resource, () => 'card');
  protected readonly rows = computed(() =>
    (this.card()?.horizons ?? []).map((horizon) => {
      const ours = toShare(horizon.hitRate);
      const simple = toShare(horizon.baselineHitRate);
      const range = likelyRange(horizon);
      return {
        horizon,
        ours,
        simple,
        range,
        verdict: judge(horizon),
        isThin: horizon.signals < ENOUGH,
        label:
          ours === null || !range
            ? 'No graded signals'
            : `TideWatch ${share(ours)}, likely between ${share(range.low)} and ${share(range.high)}. Sorting by volume ${share(simple)}.`,
      };
    }),
  );
}
