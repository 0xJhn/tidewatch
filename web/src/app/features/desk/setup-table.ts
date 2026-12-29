import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { FlowState, SetupRow } from '../../core/models';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FLOW_STATES, VERDICTS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';
import { safety } from '../coins/coin-columns';

const LOUDEST: Record<FlowState, number> = { Cluster: 4, Exit: 3, Split: 2, Hype: 1, Mixed: 0 };
const SHOWN = 15;

/** Where the price is now compared with what the watched wallets paid on average. */
export const againstEntry = ({ flow }: SetupRow): number | null =>
  flow.averageBuyPrice ? (flow.lastPriceUsd / flow.averageBuyPrice - 1) * 100 : null;

const COLUMNS = {
  name: (row) => row.flow.symbol,
  state: (row) => LOUDEST[row.state],
  safety: (row) => safety(row.verdict),
  buyers: (row) => row.flow.buyers,
  sellers: (row) => row.flow.sellers,
  net: (row) => row.flow.netUsd,
  entry: againstEntry,
  marketCap: (row) => row.flow.marketCapUsd,
  last: (row) => moment(row.flow.lastTradeAt),
} satisfies Columns<SetupRow>;

/** Coins that several watched wallets touch at the same time. */
@Component({
  selector: 'tw-setup-table',
  imports: [AgoPipe, CoinName, Delta, FlowNotice, FormatPipe, Notice, SortHeader, StateBadge],
  template: `
    <h2>
      Crowded coins <span class="faint">most watched wallets first</span>
      <span class="segments" role="group" aria-label="Period">
        @for (choice of choices; track choice.minutes) {
          <button
            type="button"
            [attr.aria-pressed]="minutes() === choice.minutes"
            (click)="minutes.set(choice.minutes)"
          >
            {{ choice.label }}
          </button>
        }
      </span>
    </h2>
    @if (rows().length) {
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="name" [sorting]="sorting" text>Coin</th>
              <th twSort="state" [sorting]="sorting">Pattern</th>
              <th twSort="safety" [sorting]="sorting">Check</th>
              <th class="r" twSort="buyers" [sorting]="sorting" tip="Smart money + KOLs.">
                Buying
              </th>
              <th class="r" twSort="sellers" [sorting]="sorting" tip="Smart money + KOLs.">
                Selling
              </th>
              <th class="r" twSort="net" [sorting]="sorting" tip="Bought minus sold.">Net</th>
              <th
                class="r"
                twSort="entry"
                [sorting]="sorting"
                tip="The last price compared with what these wallets paid on average. High means you would come in late."
              >
                Vs. their entry
              </th>
              <th class="r" twSort="marketCap" [sorting]="sorting">Market cap</th>
              <th class="r" twSort="last" [sorting]="sorting">Last trade</th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.flow.address) {
              <tr>
                <td class="fill">
                  <tw-coin-name
                    [address]="row.flow.address"
                    [symbol]="row.flow.symbol"
                    [logoUrl]="row.flow.logoUrl"
                  />
                </td>
                <td><tw-state [info]="states[row.state]" [why]="row.reason + '.'" /></td>
                <td><tw-state [info]="verdicts[row.verdict]" /></td>
                <td class="r num">
                  {{ row.flow.smartBuyers }}<span class="faint"> + </span>{{ row.flow.kolBuyers }}
                </td>
                <td class="r num">
                  {{ row.flow.smartSellers }}<span class="faint"> + </span>{{ row.flow.kolSellers }}
                </td>
                <td class="r num">{{ row.flow.netUsd | fmt: 'usd' }}</td>
                <td class="r"><tw-delta [value]="againstEntry(row)" /></td>
                <td class="r num">{{ row.flow.marketCapUsd | fmt: 'usd' }}</td>
                <td class="r muted">{{ row.flow.lastTradeAt | ago }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (resource.error()) {
      <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
    } @else if (setups()) {
      <tw-flow-notice [slim]="true" title="Nobody we watch traded in this period"
        >Quiet hours happen. Try a longer period.</tw-flow-notice
      >
    } @else {
      <tw-notice [slim]="true" loading="Counting wallets" />
    }
  `,
  styleUrl: './desk-section.scss',
})
export class SetupTable {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(15);
  protected readonly againstEntry = againstEntry;
  protected readonly states = FLOW_STATES;
  protected readonly verdicts = VERDICTS;
  protected readonly choices = [
    { minutes: 15, label: '15 min' },
    { minutes: 60, label: '1 h' },
    { minutes: 360, label: '6 h' },
    { minutes: 1440, label: '24 h' },
  ];
  protected readonly minutes = signal(60);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly resource = rxResource({
    params: () => ({ minutes: this.minutes(), tick: this.tick() }),
    stream: ({ params }) => this.api.setups(params.minutes),
  });
  protected readonly setups = latestValue(this.resource, this.minutes);
  protected readonly rows = computed(() =>
    sortRows(this.setups() ?? [], COLUMNS, this.sorting.order()).slice(0, SHOWN),
  );
}
