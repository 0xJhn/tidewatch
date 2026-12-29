import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { Narrative } from '../../core/models';
import { Panels } from '../../core/panels';
import { MOODS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';

const SHOWN = 8;

const COLUMNS = {
  name: (n) => n.name,
  mood: (n) => n.buyers - n.sellers,
  buyers: (n) => n.buyers,
  sellers: (n) => n.sellers,
  net: (n) => n.netUsd,
  before: (n) => n.netUsdBefore,
  volume: (n) => n.volumeUsd,
} satisfies Columns<Narrative>;

/** Which stories the watched wallets put money in this hour. */
@Component({
  selector: 'tw-narrative-table',
  imports: [Delta, FlowNotice, FormatPipe, Notice, RouterLink, SortHeader, StateBadge],
  template: `
    <h2>Strong narratives <span class="faint">watched wallets, last hour</span></h2>
    @if (rows().length) {
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="name" [sorting]="sorting" text>Narrative</th>
              <th twSort="mood" [sorting]="sorting" tip="Sorted by buyers minus sellers.">Money</th>
              <th class="r" twSort="buyers" [sorting]="sorting">Buying</th>
              <th class="r" twSort="sellers" [sorting]="sorting">Selling</th>
              <th class="r" twSort="net" [sorting]="sorting" tip="Bought minus sold.">Net 1 h</th>
              <th class="r" twSort="before" [sorting]="sorting">Hour before</th>
              <th
                class="r"
                twSort="volume"
                [sorting]="sorting"
                tip="Everyone's trading in its trending coins, without faked volume."
              >
                Volume 1 h
              </th>
              <th scope="col">Leading coins</th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.slug) {
              <tr>
                <td>
                  <span class="icon" aria-hidden="true">{{ row.icon }}</span>
                  <a routerLink="/" [queryParams]="{ theme: row.slug }">{{ row.name }}</a>
                </td>
                <td><tw-state [info]="moods[row.mood]" [why]="row.summary" /></td>
                <td class="r num">{{ row.buyers }}</td>
                <td class="r num">{{ row.sellers }}</td>
                <td class="r num">{{ row.netUsd | fmt: 'usd' }}</td>
                <td class="r num muted">{{ row.netUsdBefore | fmt: 'usd' }}</td>
                <td class="r num">{{ row.volumeUsd | fmt: 'usd' }}</td>
                <td class="fill">
                  @for (coin of row.topCoins; track coin.address) {
                    <span class="coin">
                      <button
                        type="button"
                        class="link-btn"
                        (click)="panels.openCoin(coin.address)"
                      >
                        {{ coin.symbol }}
                      </button>
                      <tw-delta [value]="coin.change1h" />
                    </span>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (resource.error()) {
      <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
    } @else if (narratives()) {
      <tw-flow-notice [slim]="true" title="No story stands out yet"
        >Watched wallets have to trade coins that belong to a theme.</tw-flow-notice
      >
    } @else {
      <tw-notice [slim]="true" loading="Following the money" />
    }
  `,
  styleUrl: './desk-section.scss',
})
export class NarrativeTable {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(30);
  protected readonly panels = inject(Panels);
  protected readonly moods = MOODS;
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly resource = rxResource({
    params: () => ({ tick: this.tick() }),
    stream: () => this.api.narratives(),
  });
  protected readonly narratives = latestValue(this.resource, () => 'narratives');
  protected readonly rows = computed(() =>
    sortRows(this.narratives() ?? [], COLUMNS, this.sorting.order()).slice(0, SHOWN),
  );
}
