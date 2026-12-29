import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { ScoreLine } from '../../core/models';
import { FLOW_STATES } from '../../shared/format/flow-state';
import { duration } from '../../shared/format/format';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { StateBadge } from '../../shared/ui/state-badge';
import { ENOUGH } from './verdict';

const COLUMNS = {
  state: (line) => FLOW_STATES[line.state].label,
  horizon: (line) => line.horizonMinutes,
  graded: (line) => line.graded,
  hitRate: (line) => line.hitRate,
  change: (line) => line.medianChange,
  peak: (line) => line.medianPeak,
  control: (line) => line.controlChange,
} satisfies Columns<ScoreLine>;

/** Do the smart-money alerts mean anything? Compared with another coin picked at the same moment. */
@Component({
  selector: 'tw-alert-scorecard',
  imports: [Delta, FlowNotice, FormatPipe, SortHeader, StateBadge],
  template: `
    <h2>Smart-money alerts</h2>
    <p class="muted">
      What the price did after each kind of alert, next to another trending coin from the same
      moment. An alert is only worth something if it beats that coin. Rows with fewer than
      {{ enough }} graded alerts are dimmed: that can be luck.
    </p>
    @if (rows().length) {
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="state" [sorting]="sorting" text>Alert</th>
              <th twSort="horizon" [sorting]="sorting">After</th>
              <th class="r" twSort="graded" [sorting]="sorting">Graded</th>
              <th
                class="r"
                twSort="hitRate"
                [sorting]="sorting"
                tip="Buys are right when the price rose, exits when it fell."
              >
                Right
              </th>
              <th class="r" twSort="change" [sorting]="sorting">Middle change</th>
              <th class="r" twSort="control" [sorting]="sorting">Other coin</th>
              <th
                class="r"
                twSort="peak"
                [sorting]="sorting"
                tip="The middle of the highest rise in that time. Nobody sells exactly at the top."
              >
                Highest on the way
              </th>
            </tr>
          </thead>
          <tbody>
            @for (line of rows(); track line.state + line.horizonMinutes) {
              <tr [class.thin]="line.graded < enough">
                <td class="fill"><tw-state [info]="states[line.state]" /></td>
                <td>{{ after(line.horizonMinutes) }}</td>
                <td class="r num">{{ line.graded }}</td>
                <td class="r num">{{ line.hitRate | fmt: 'share' }}</td>
                <td class="r"><tw-delta [value]="line.medianChange" /></td>
                <td class="r"><tw-delta [value]="line.controlChange" /></td>
                <td class="r"><tw-delta [value]="line.medianPeak" /></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (lines()) {
      <tw-flow-notice [slim]="true" title="No alert has been graded yet"
        >The first grade comes 15 minutes after an alert.</tw-flow-notice
      >
    }
  `,
  styles: `
    h2 {
      padding: var(--gap-6) var(--edge) var(--gap-1);
    }
    p {
      max-width: 90ch;
      padding: 0 var(--edge) var(--gap-3);
    }
    .thin {
      opacity: 0.55;
    }
  `,
})
export class AlertScorecard {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(60);
  protected readonly enough = ENOUGH;
  protected readonly states = FLOW_STATES;
  protected readonly after = (minutes: number) => duration(minutes * 60_000);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly lines = latestValue(
    rxResource({ params: () => ({ tick: this.tick() }), stream: () => this.api.scorecard() }),
    () => 'scorecard',
  );
  protected readonly rows = computed(() =>
    sortRows(this.lines() ?? [], COLUMNS, this.sorting.order()),
  );
}
