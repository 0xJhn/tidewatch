import { Component, computed, inject, signal } from '@angular/core';
import { CoinCard } from '../../core/models';
import { DesktopNotice } from '../../core/desktop-notice';
import { Panels } from '../../core/panels';
import { MOST_WATCHED, WatchStore } from '../../core/watch/watch-store';
import { WatchedCoin } from '../../core/watch/watched-coin';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FLOW_STATES, VERDICTS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { Flash } from '../../shared/motion/flash';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';
import { COIN_COLUMNS } from '../coins/coin-columns';

interface Row {
  watched: WatchedCoin;
  /** Missing until the first answer, or when GMGN doesn't know the coin. */
  card: CoinCard | null;
  sinceAdded: number | null;
}

const onCard = (read: (card: CoinCard) => string | number | null | undefined) => (row: Row) =>
  row.card ? read(row.card) : null;

const COLUMNS = {
  name: (row) => row.watched.symbol,
  safety: onCard(COIN_COLUMNS.safety),
  price: onCard(COIN_COLUMNS.price),
  sinceAdded: (row) => row.sinceAdded,
  change5m: onCard(COIN_COLUMNS.change5m),
  change1h: onCard(COIN_COLUMNS.change1h),
  liquidity: onCard(COIN_COLUMNS.liquidity),
  marketCap: onCard(COIN_COLUMNS.marketCap),
  net: onCard(COIN_COLUMNS.net),
  added: (row) => moment(row.watched.addedAt),
} satisfies Columns<Row>;

const ADDRESS = /^[1-9A-HJ-NP-Za-km-z]{32,44}$/;

@Component({
  selector: 'tw-watchlist-page',
  imports: [
    AgoPipe,
    CoinName,
    Delta,
    Flash,
    FlowNotice,
    FormatPipe,
    Notice,
    SortHeader,
    StateBadge,
  ],
  templateUrl: './watchlist-page.html',
  styleUrl: './watchlist-page.scss',
})
export class WatchlistPage {
  protected readonly store = inject(WatchStore);
  protected readonly desktop = inject(DesktopNotice);
  protected readonly panels = inject(Panels);

  protected readonly most = MOST_WATCHED;
  protected readonly swingChoices = [10, 20, 30, 50];
  protected readonly states = FLOW_STATES;
  protected readonly verdicts = VERDICTS;
  protected readonly problem = signal('');
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly rows = computed(() => {
    const cards = new Map((this.store.cards() ?? []).map((card) => [card.coin.address, card]));
    const rows = this.store.coins().map((watched) => toRow(watched, cards.get(watched.address)));
    return sortRows(rows, COLUMNS, this.sorting.order());
  });

  constructor() {
    this.store.markSeen();
  }

  protected add(field: HTMLInputElement): void {
    const address = field.value.trim();
    if (!ADDRESS.test(address)) {
      this.problem.set("That isn't a Solana address. It has 32 to 44 letters and numbers.");
      return;
    }
    this.problem.set('');
    this.store.add({ address, symbol: address.slice(0, 6), priceUsd: null });
    field.value = '';
  }
}

export function toRow(watched: WatchedCoin, card: CoinCard | undefined): Row {
  const price = card?.coin.priceUsd;
  return {
    watched,
    card: card ?? null,
    sinceAdded: price && watched.priceWhenAdded ? (price / watched.priceWhenAdded - 1) * 100 : null,
  };
}
