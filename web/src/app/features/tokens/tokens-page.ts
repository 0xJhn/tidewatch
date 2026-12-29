import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import {
  catchError,
  debounceTime,
  distinctUntilChanged,
  forkJoin,
  map,
  of,
  skip as skipFirst,
} from 'rxjs';
import { DiscoveryApi } from '../../core/api/discovery-api';
import { TrustApi } from '../../core/api/trust-api';
import { Clock } from '../../core/clock';
import { Page, TokenSort, TrustScore } from '../../core/models';
import { RadarStore } from '../../core/radar/radar-store';
import { FormatPipe } from '../../shared/format/format-pipe';
import { duration } from '../../shared/format/format';
import { latestValue } from '../../shared/latest-value';
import { Flash } from '../../shared/motion/flash';
import { SortHeader } from '../../shared/sort/sort-header';
import { Sorting } from '../../shared/sort/sorting';
import { Avatar } from '../../shared/ui/avatar';
import { Delta } from '../../shared/ui/delta';
import { Notice } from '../../shared/ui/notice';
import { Pager } from '../../shared/ui/pager';
import { Suspicion } from '../../shared/ui/suspicion';
import { TokenDrawer } from './token-drawer';

const TAKE = 50;
const MOST = 200;

@Component({
  selector: 'tw-tokens-page',
  imports: [Avatar, Delta, Flash, FormatPipe, Notice, Pager, SortHeader, Suspicion, TokenDrawer],
  templateUrl: './tokens-page.html',
  styleUrl: './tokens-page.scss',
})
export class TokensPage {
  /** Address of the open token, from `?token=`. */
  readonly token = input<string>();
  /** The router binds undefined when `?search=` is missing. */
  readonly search = input('', { transform: (value: string | undefined) => value ?? '' });

  private readonly discovery = inject(DiscoveryApi);
  private readonly trust = inject(TrustApi);
  private readonly store = inject(RadarStore);
  private readonly router = inject(Router);
  private readonly clock = inject(Clock);

  protected readonly take = TAKE;
  protected readonly typed = signal('');
  /** The list is longer than a page, so the service sorts it. */
  protected readonly sorting = new Sorting<TokenSort>();
  private readonly question = computed(() => ({
    search: this.search(),
    order: this.sorting.order(),
  }));
  protected readonly skip = linkedSignal({ source: this.question, computation: () => 0 });

  protected readonly resource = rxResource({
    params: () => ({ ...this.question(), skip: this.skip(), tick: this.store.live()?.asOf }),
    stream: ({ params }) => this.discovery.tokens(params.search, params.order, params.skip, TAKE),
  });
  /** Rows stay until the sorted ones arrive. Otherwise the header you just pressed would vanish. */
  protected readonly page = latestValue(this.resource, () => this.search());

  /** The API can't filter scores by address, so load the flagged ones and look tokens up. */
  private readonly flagged = rxResource({
    params: () => ({ tick: this.store.live()?.asOf }),
    stream: () =>
      forkJoin([this.trust.list('High', 0, MOST), this.trust.list('Medium', 0, MOST)]).pipe(
        map(indexFlagged),
        catchError(() => of(undefined)),
      ),
  });
  protected readonly scores = latestValue(this.flagged, () => 'scores');
  protected readonly rows = computed(() => this.page()?.items ?? []);

  constructor() {
    toObservable(this.typed)
      .pipe(skipFirst(1), debounceTime(250), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((search) => this.go({ search: search.trim() || null }));
  }

  protected go(queryParams: { search?: string | null; token?: string | null }): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }

  protected age(iso: string | null): string {
    return iso ? duration(this.clock.now() - Date.parse(iso)) : '–';
  }
}

export interface FlaggedScores {
  byAddress: ReadonlyMap<string, TrustScore>;
  /** False when there are more flagged tokens than one request returns, so absence proves nothing. */
  isComplete: boolean;
}

export function indexFlagged(pages: Page<TrustScore>[]): FlaggedScores {
  return {
    byAddress: new Map(pages.flatMap((page) => page.items).map((s) => [s.tokenAddress, s])),
    isComplete: pages.every((page) => page.items.length >= page.total),
  };
}
