import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { CoinsApi } from '../../core/api/coins-api';
import { CreatedCoin } from '../../core/models';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Notice } from '../../shared/ui/notice';

const SHOWN = 10;

const COLUMNS = {
  name: (coin) => coin.symbol,
  graduated: (coin) => Number(coin.graduated),
  peak: (coin) => coin.highestMarketCapUsd,
  now: (coin) => coin.marketCapUsd,
} satisfies Columns<CreatedCoin>;

/** What else the maker of this coin launched, and how that ended. */
@Component({
  selector: 'tw-creator-section',
  imports: [CoinName, FormatPipe, Notice, SortHeader],
  template: `
    <section>
      <h3>Who made it</h3>
      @if (record(); as record) {
        <p class="line muted">{{ record.summary }}</p>
        @if (rows().length > 1) {
          <table class="table">
            <thead>
              <tr>
                <th twSort="name" [sorting]="sorting" text>Coin</th>
                <th twSort="graduated" [sorting]="sorting">Graduated</th>
                <th class="r" twSort="peak" [sorting]="sorting">Highest cap</th>
                <th class="r" twSort="now" [sorting]="sorting">Cap now</th>
              </tr>
            </thead>
            <tbody>
              @for (coin of rows(); track coin.address) {
                <tr>
                  <td class="fill">
                    <tw-coin-name
                      [address]="coin.address"
                      [symbol]="coin.symbol"
                      [logoUrl]="coin.logoUrl"
                    />
                  </td>
                  <td>{{ coin.graduated ? 'Yes' : 'No' }}</td>
                  <td class="r num">{{ coin.highestMarketCapUsd | fmt: 'usd' }}</td>
                  <td class="r num">{{ coin.marketCapUsd | fmt: 'usd' }}</td>
                </tr>
              }
            </tbody>
          </table>
        }
      } @else if (resource.error()) {
        <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
      } @else {
        <p class="muted">Looking up their history</p>
      }
    </section>
  `,
  styleUrl: './sheet.scss',
})
export class CreatorSection {
  readonly wallet = input.required<string>();
  private readonly api = inject(CoinsApi);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly resource = rxResource({
    params: () => ({ wallet: this.wallet() }),
    stream: ({ params }) => this.api.creator(params.wallet),
  });
  protected readonly record = latestValue(this.resource, this.wallet);
  protected readonly rows = computed(() =>
    sortRows(this.record()?.coins ?? [], COLUMNS, this.sorting.order()).slice(0, SHOWN),
  );
}
