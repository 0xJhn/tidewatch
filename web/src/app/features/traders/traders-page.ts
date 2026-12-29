import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { TraderRow, WalletKind } from '../../core/models';
import { Panels } from '../../core/panels';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { duration } from '../../shared/format/format';
import { WALLET_KINDS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';
import { TraderName } from '../../shared/ui/trader-name';
import { followable } from './followable';

const SHOWN = 200;

const COLUMNS = {
  name: (row) => row.trader.name ?? row.trader.wallet,
  early: (row) => row.early,
  profit: (row) => row.stats?.profitUsd,
  winRate: (row) => row.stats?.winRate,
  coins: (row) => row.stats?.coins,
  hold: (row) => row.stats?.holdSeconds,
  follow: (row) => followable(row.checks).rank,
  trades: (row) => row.trades,
  net: (row) => row.netUsd,
  last: (row) => moment(row.lastTradeAt),
} satisfies Columns<TraderRow>;

@Component({
  selector: 'tw-traders-page',
  imports: [AgoPipe, FlowNotice, FormatPipe, Notice, SortHeader, StateBadge, TraderName],
  templateUrl: './traders-page.html',
  styleUrl: './traders-page.scss',
})
export class TradersPage {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(30);
  protected readonly panels = inject(Panels);
  protected readonly kinds = WALLET_KINDS;
  protected readonly followable = followable;
  protected readonly choices: { kind: WalletKind | null; label: string }[] = [
    { kind: null, label: 'All' },
    { kind: 'Smart', label: 'Smart money' },
    { kind: 'Kol', label: 'KOL' },
  ];
  protected readonly kind = signal<WalletKind | null>(null);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();

  protected readonly resource = rxResource({
    params: () => ({ tick: this.tick() }),
    stream: () => this.api.traders(),
  });
  protected readonly traders = latestValue(this.resource, () => 'traders');
  protected readonly rows = computed(() => {
    const kind = this.kind();
    const chosen = (this.traders() ?? []).filter((row) => !kind || row.trader.kind === kind);
    return sortRows(chosen, COLUMNS, this.sorting.order()).slice(0, SHOWN);
  });

  protected hold(seconds: number | null | undefined): string {
    return seconds ? duration(seconds * 1000) : '–';
  }
}
