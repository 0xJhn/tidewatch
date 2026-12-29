import { Component, computed, inject } from '@angular/core';
import { AlertStore } from '../../core/alerts/alert-store';
import { Clock } from '../../core/clock';
import { FlowAlert } from '../../core/models';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FLOW_STATES } from '../../shared/format/flow-state';
import { duration } from '../../shared/format/format';
import { FormatPipe } from '../../shared/format/format-pipe';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';

const SHOWN = 12;
const MINUTE_MS = 60_000;

const changeAfter = (alert: FlowAlert, minutes: number) =>
  alert.outcomes.find((outcome) => outcome.horizonMinutes === minutes)?.change ?? null;

const COLUMNS = {
  at: (alert) => moment(alert.at),
  name: (alert) => alert.symbol,
  state: (alert) => FLOW_STATES[alert.state].label,
  marketCap: (alert) => alert.marketCapUsd,
  after15: (alert) => changeAfter(alert, 15),
  after60: (alert) => changeAfter(alert, 60),
  after360: (alert) => changeAfter(alert, 360),
} satisfies Columns<FlowAlert>;

/** The latest alerts and what the price did afterwards. */
@Component({
  selector: 'tw-alert-table',
  imports: [AgoPipe, CoinName, Delta, FlowNotice, FormatPipe, Notice, SortHeader, StateBadge],
  template: `
    <h2>Alerts <span class="faint">and what the price did next</span></h2>
    @if (rows().length) {
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="at" [sorting]="sorting">Time</th>
              <th twSort="name" [sorting]="sorting" text>Coin</th>
              <th twSort="state" [sorting]="sorting" text>Pattern</th>
              <th scope="col">Why</th>
              <th
                class="r"
                twSort="marketCap"
                [sorting]="sorting"
                tip="At the moment of the alert."
              >
                Market cap
              </th>
              <th class="r" twSort="after15" [sorting]="sorting">15 min later</th>
              <th class="r" twSort="after60" [sorting]="sorting">1 h later</th>
              <th class="r" twSort="after360" [sorting]="sorting">6 h later</th>
            </tr>
          </thead>
          <tbody>
            @for (alert of rows(); track alert.id) {
              <tr>
                <td class="muted">{{ alert.at | ago }}</td>
                <td>
                  <tw-coin-name
                    [address]="alert.coinAddress"
                    [symbol]="alert.symbol"
                    [logoUrl]="alert.logoUrl"
                  />
                </td>
                <td><tw-state [info]="states[alert.state]" /></td>
                <td class="fill muted" [title]="alert.reason">{{ alert.reason }}</td>
                <td class="r num">{{ alert.marketCapUsd | fmt: 'usd' }}</td>
                @for (minutes of horizons; track minutes) {
                  <td class="r">
                    @if (outcome(alert, minutes); as result) {
                      <tw-delta [value]="result.change" />
                    } @else {
                      <span class="faint">{{ waiting(alert, minutes) }}</span>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (store.resource.error() && !store.alerts()) {
      <tw-notice
        [slim]="true"
        [failure]="store.resource.error()"
        (retry)="store.resource.reload()"
      />
    } @else if (store.alerts()) {
      <tw-flow-notice [slim]="true" title="No alerts yet"
        >One appears when several watched wallets buy or leave the same coin.</tw-flow-notice
      >
    } @else {
      <tw-notice [slim]="true" loading="Fetching alerts" />
    }
  `,
  styleUrl: './desk-section.scss',
})
export class AlertTable {
  private readonly clock = inject(Clock);
  protected readonly store = inject(AlertStore);
  protected readonly states = FLOW_STATES;
  protected readonly horizons = [15, 60, 360];
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly rows = computed(() =>
    sortRows(this.store.alerts()?.items ?? [], COLUMNS, this.sorting.order()).slice(0, SHOWN),
  );

  protected outcome(alert: FlowAlert, minutes: number) {
    return alert.outcomes.find((outcome) => outcome.horizonMinutes === minutes);
  }

  protected waiting(alert: FlowAlert, minutes: number): string {
    const left = Date.parse(alert.at) + minutes * MINUTE_MS - this.clock.now();
    return left > 0 ? `In ${duration(left)}` : '–';
  }
}
