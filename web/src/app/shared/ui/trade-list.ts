import { Component, computed, inject, input } from '@angular/core';
import { Trade } from '../../core/models';
import { Panels } from '../../core/panels';
import { AgoPipe } from '../format/ago-pipe';
import { shortAddress } from '../format/format';
import { WALLET_KINDS } from '../format/flow-state';
import { FormatPipe } from '../format/format-pipe';
import { SortHeader } from '../sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../sort/sorting';

const COLUMNS = {
  at: (trade) => moment(trade.at),
  side: (trade) => trade.side,
  who: (trade) => trade.wallet,
  coin: (trade) => trade.symbol,
  amount: (trade) => trade.amountUsd,
  marketCap: (trade) => trade.marketCapUsd,
} satisfies Columns<Trade>;

/** Trades of one coin (then it names the traders) or of one trader (then it names the coins). */
@Component({
  selector: 'tw-trade-list',
  imports: [AgoPipe, FormatPipe, SortHeader],
  template: `
    <div class="scroll">
      <table class="table">
        <thead>
          <tr>
            <th twSort="at" [sorting]="sorting">Time</th>
            <th twSort="side" [sorting]="sorting" text>Side</th>
            @if (names() === 'trader') {
              <th twSort="who" [sorting]="sorting" text>Trader</th>
            } @else {
              <th twSort="coin" [sorting]="sorting" text>Coin</th>
            }
            <th class="r" twSort="amount" [sorting]="sorting">Amount</th>
            <th class="r" twSort="marketCap" [sorting]="sorting">Market cap</th>
          </tr>
        </thead>
        <tbody>
          @for (trade of rows(); track trade.id) {
            <tr>
              <td class="muted">{{ trade.at | ago }}</td>
              <td [class]="trade.side">{{ trade.side === 'Buy' ? 'Bought' : 'Sold' }}</td>
              <td class="fill">
                @if (names() === 'trader') {
                  <button
                    type="button"
                    class="link-btn num"
                    (click)="panels.openTrader(trade.wallet)"
                  >
                    {{ short(trade.wallet) }}
                  </button>
                  <span class="faint">{{ kinds[trade.kind] }}</span>
                } @else {
                  <button
                    type="button"
                    class="link-btn"
                    (click)="panels.openCoin(trade.coinAddress)"
                  >
                    {{ trade.symbol }}
                  </button>
                }
              </td>
              <td class="r num">{{ trade.amountUsd | fmt: 'usd' }}</td>
              <td class="r num">{{ trade.marketCapUsd | fmt: 'usd' }}</td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: `
    .scroll {
      overflow: auto;
      max-height: 320px;
    }
    .table td,
    .table th {
      padding-inline: 0 var(--gap-3);
    }
    .link-btn {
      margin-right: var(--gap-2);
      font-weight: 600;
    }
    .Buy {
      color: var(--up);
    }
    .Sell {
      color: var(--down);
    }
  `,
})
export class TradeList {
  readonly trades = input.required<Trade[]>();
  readonly names = input.required<'trader' | 'coin'>();
  protected readonly panels = inject(Panels);
  protected readonly kinds = WALLET_KINDS;
  protected readonly short = shortAddress;
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly rows = computed(() => sortRows(this.trades(), COLUMNS, this.sorting.order()));
}
