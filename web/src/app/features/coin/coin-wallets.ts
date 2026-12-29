import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { CoinsApi } from '../../core/api/coins-api';
import { CoinWallet, WalletGroup } from '../../core/models';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { Notice } from '../../shared/ui/notice';
import { TraderName } from '../../shared/ui/trader-name';

const COLUMNS = {
  name: (row) => row.name ?? row.wallet,
  bought: (row) => row.boughtUsd,
  sold: (row) => row.soldUsd,
  holding: (row) => row.holdingUsd,
  share: (row) => row.supplyShare,
  profit: (row) => row.profitUsd,
} satisfies Columns<CoinWallet>;

/** Who is in this coin, and how they are doing. */
@Component({
  selector: 'tw-coin-wallets',
  imports: [FormatPipe, Notice, SortHeader, TraderName],
  template: `
    <section>
      <div class="bar">
        <h3>Who is in it</h3>
        <div class="segments" role="group" aria-label="Which wallets">
          @for (choice of groups; track choice.group) {
            <button
              type="button"
              [attr.aria-pressed]="group() === choice.group"
              (click)="group.set(choice.group)"
            >
              {{ choice.label }}
            </button>
          }
        </div>
      </div>
      @if (rows().length) {
        <div class="table-scroll">
          <table class="table">
            <thead>
              <tr>
                <th twSort="name" [sorting]="sorting" text>Wallet</th>
                <th class="r" twSort="bought" [sorting]="sorting">Bought</th>
                <th class="r" twSort="sold" [sorting]="sorting">Sold</th>
                <th class="r" twSort="holding" [sorting]="sorting">Holds</th>
                <th class="r" twSort="share" [sorting]="sorting" tip="Share of all coins.">
                  Share
                </th>
                <th class="r" twSort="profit" [sorting]="sorting">Profit</th>
              </tr>
            </thead>
            <tbody>
              @for (row of rows(); track row.wallet) {
                <tr>
                  <td class="fill"><tw-trader-name [trader]="row" /></td>
                  <td class="r num">{{ row.boughtUsd | fmt: 'usd' }}</td>
                  <td class="r num">{{ row.soldUsd | fmt: 'usd' }}</td>
                  <td class="r num">{{ row.holdingUsd | fmt: 'usd' }}</td>
                  <td class="r num">{{ row.supplyShare | fmt: 'share' }}</td>
                  <td class="r num">{{ row.profitUsd | fmt: 'usd' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      } @else if (resource.error()) {
        <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
      } @else {
        <p class="muted">{{ wallets() ? 'Nobody of this kind.' : 'Fetching wallets' }}</p>
      }
    </section>
  `,
  styleUrl: './sheet.scss',
})
export class CoinWallets {
  readonly address = input.required<string>();
  private readonly api = inject(CoinsApi);

  protected readonly groups: { group: WalletGroup; label: string }[] = [
    { group: 'Smart', label: 'Smart money' },
    { group: 'Kol', label: 'KOLs' },
    { group: 'Winners', label: 'Top profits' },
    { group: 'Holders', label: 'Biggest' },
  ];
  protected readonly group = signal<WalletGroup>('Smart');
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly resource = rxResource({
    params: () => ({ address: this.address(), group: this.group() }),
    stream: ({ params }) => this.api.wallets(params.address, params.group),
  });
  protected readonly wallets = latestValue(
    this.resource,
    () => `${this.address()}|${this.group()}`,
  );
  protected readonly rows = computed(() =>
    sortRows(this.wallets() ?? [], COLUMNS, this.sorting.order()),
  );
}
