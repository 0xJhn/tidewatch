import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { CoinsApi } from '../../core/api/coins-api';
import { Clock } from '../../core/clock';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { latestValue } from '../../shared/latest-value';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { BOARDS, BOARD_GROUPS, BoardKey } from './boards';
import { CoinTable } from './coin-table';

@Component({
  selector: 'tw-coins-page',
  imports: [AgoPipe, CoinTable, FlowNotice, Notice],
  templateUrl: './coins-page.html',
  styleUrl: './coins-page.scss',
})
export class CoinsPage {
  /** Which list, from `?list=`. */
  readonly list = input<string>();
  private readonly api = inject(CoinsApi);
  private readonly router = inject(Router);
  private readonly tick = inject(Clock).every(15);

  protected readonly boards = BOARDS;
  protected readonly groups = BOARD_GROUPS;
  protected readonly key = computed<BoardKey>(() => {
    const list = this.list() ?? '';
    return list in BOARDS ? (list as BoardKey) : '1h';
  });
  protected readonly board = computed(() => BOARDS[this.key()]);
  protected readonly hidesRisky = signal(false);

  protected readonly resource = rxResource({
    params: () => ({ board: this.board(), tick: this.tick() }),
    stream: ({ params }) => params.board.load(this.api),
  });
  protected readonly answer = latestValue(this.resource, this.key);
  protected readonly cards = computed(() =>
    (this.answer()?.coins ?? []).filter(
      (card) => !this.hidesRisky() || card.inspection.verdict !== 'Risky',
    ),
  );
  protected readonly hidden = computed(
    () => (this.answer()?.coins.length ?? 0) - this.cards().length,
  );

  protected choose(list: BoardKey): void {
    void this.router.navigate([], { queryParams: { list }, queryParamsHandling: 'merge' });
  }
}
