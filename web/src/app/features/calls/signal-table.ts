import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { MarketSignal, SignalType } from '../../core/models';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { SIGNAL_TYPES } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';

const TAKE = 200;

export const sinceSignal = ({ marketCapThenUsd, marketCapUsd }: MarketSignal): number | null =>
  marketCapThenUsd && marketCapUsd ? (marketCapUsd / marketCapThenUsd - 1) * 100 : null;

const COLUMNS = {
  at: (row) => moment(row.at),
  coin: (row) => row.symbol,
  type: (row) => SIGNAL_TYPES[row.type],
  then: (row) => row.marketCapThenUsd,
  now: (row) => row.marketCapUsd,
  change: sinceSignal,
  times: (row) => row.times,
} satisfies Columns<MarketSignal>;

@Component({
  selector: 'tw-signal-table',
  imports: [AgoPipe, CoinName, Delta, FlowNotice, FormatPipe, Notice, SortHeader],
  template: `
    <label class="pick">
      <span class="muted">Show</span>
      <select class="input" (change)="type.set($any($event.target).value || null)">
        <option value="">All signals</option>
        @for (item of types; track item) {
          <option [value]="item">{{ names[item] }}</option>
        }
      </select>
    </label>
    @if (rows().length) {
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="at" [sorting]="sorting">Time</th>
              <th twSort="coin" [sorting]="sorting" text>Coin</th>
              <th twSort="type" [sorting]="sorting" text>Signal</th>
              <th class="r" twSort="then" [sorting]="sorting">Cap at signal</th>
              <th class="r" twSort="now" [sorting]="sorting">Cap now</th>
              <th class="r" twSort="change" [sorting]="sorting">Since then</th>
              <th
                class="r"
                twSort="times"
                [sorting]="sorting"
                tip="How often this coin set off a signal so far. Late ones are often the least useful."
              >
                Signal no.
              </th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.id) {
              <tr>
                <td class="muted">{{ row.at | ago }}</td>
                <td class="fill">
                  <tw-coin-name
                    [address]="row.coinAddress"
                    [symbol]="row.symbol"
                    [logoUrl]="row.logoUrl"
                    [note]="row.name"
                  />
                </td>
                <td>{{ names[row.type] }}</td>
                <td class="r num">{{ row.marketCapThenUsd | fmt: 'usd' }}</td>
                <td class="r num">{{ row.marketCapUsd | fmt: 'usd' }}</td>
                <td class="r"><tw-delta [value]="sinceSignal(row)" /></td>
                <td class="r num">{{ row.times }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (resource.error()) {
      <tw-notice [failure]="resource.error()" (retry)="resource.reload()" />
    } @else if (signals()) {
      <tw-flow-notice title="No signals of this kind yet"
        >GMGN is asked for new ones every minute.</tw-flow-notice
      >
    } @else {
      <tw-notice loading="Fetching signals" />
    }
  `,
  styles: `
    .pick {
      display: flex;
      align-items: center;
      gap: var(--gap-2);
      width: 260px;
      padding: 0 0 var(--gap-3) var(--edge);
    }
    .table .fill {
      min-width: 220px;
    }
  `,
})
export class SignalTable {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(30);
  protected readonly names = SIGNAL_TYPES;
  protected readonly types = Object.keys(SIGNAL_TYPES) as SignalType[];
  protected readonly sinceSignal = sinceSignal;
  protected readonly type = signal<SignalType | null>(null);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly resource = rxResource({
    params: () => ({ type: this.type(), tick: this.tick() }),
    stream: ({ params }) => this.api.signals(params.type, TAKE),
  });
  protected readonly signals = latestValue(this.resource, () => this.type() ?? 'all');
  protected readonly rows = computed(() =>
    sortRows(this.signals() ?? [], COLUMNS, this.sorting.order()),
  );
}
