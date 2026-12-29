import { Component, computed, inject, input } from '@angular/core';
import { Clock } from '../../core/clock';
import { CoinCard } from '../../core/models';
import { Panels } from '../../core/panels';
import { VERDICTS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { duration } from '../../shared/format/format';
import { Flash } from '../../shared/motion/flash';
import { SortHeader } from '../../shared/sort/sort-header';
import { Sorting, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Delta } from '../../shared/ui/delta';
import { StateBadge } from '../../shared/ui/state-badge';
import { WatchButton } from '../../shared/ui/watch-button';
import { COIN_COLUMNS } from './coin-columns';

@Component({
  selector: 'tw-coin-table',
  imports: [CoinName, Delta, Flash, FormatPipe, SortHeader, StateBadge, WatchButton],
  templateUrl: './coin-table.html',
  styleUrl: './coin-table.scss',
})
export class CoinTable {
  readonly cards = input.required<CoinCard[]>();
  readonly showsProgress = input(false);
  protected readonly panels = inject(Panels);
  private readonly clock = inject(Clock);

  protected readonly verdicts = VERDICTS;
  protected readonly sorting = new Sorting<keyof typeof COIN_COLUMNS>();
  protected readonly rows = computed(() =>
    sortRows(this.cards(), COIN_COLUMNS, this.sorting.order()),
  );

  protected age(iso: string | null): string {
    return iso ? duration(this.clock.now() - Date.parse(iso)) : '–';
  }

  /** The checks that didn't pass, for the verdict's tooltip. */
  protected warnings(card: CoinCard): string {
    return card.inspection.checks
      .filter((check) => check.level !== 'Pass')
      .map((check) => `${check.label}: ${check.detail}.`)
      .join(' ');
  }
}
