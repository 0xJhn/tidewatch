import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { of } from 'rxjs';
import { change } from '../../shared/format/format';
import { latestValue } from '../../shared/latest-value';
import { CoinsApi } from '../api/coins-api';
import { Clock } from '../clock';
import { DesktopNotice } from '../desktop-notice';
import { Coin, CoinCard } from '../models';
import { WatchMemory } from './watch-memory';
import { Swing, WatchedCoin, follow } from './watched-coin';

/** The API checks at most this many coins at once. */
export const MOST_WATCHED = 20;
const EVERY_SECONDS = 30;
const SWINGS_KEPT = 50;

/** The coins you follow. Prices keep coming in on every page, so a swing is never missed. */
@Injectable({ providedIn: 'root' })
export class WatchStore {
  private readonly api = inject(CoinsApi);
  private readonly desktop = inject(DesktopNotice);
  private readonly memory = inject(WatchMemory);
  private readonly clock = inject(Clock);
  private readonly tick = this.clock.every(EVERY_SECONDS);
  private readonly remembered = this.memory.load();

  readonly coins = signal<WatchedCoin[]>(this.remembered.coins);
  readonly swingPercent = signal(this.remembered.swingPercent);
  readonly swings = signal<Swing[]>([]);
  readonly unseen = signal(0);
  readonly isFull = computed(() => this.coins().length >= MOST_WATCHED);

  private readonly addresses = computed(() => this.coins().map((coin) => coin.address), {
    equal: (a, b) => a.join() === b.join(),
  });
  readonly resource = rxResource({
    params: () => ({ addresses: this.addresses(), tick: this.tick() }),
    stream: ({ params }) =>
      params.addresses.length ? this.api.watched(params.addresses) : of<CoinCard[]>([]),
  });
  readonly cards = latestValue(this.resource, () => 'cards');

  constructor() {
    effect(() => {
      const cards = this.cards() ?? [];
      untracked(() => this.compare(cards));
    });
    effect(() => this.memory.save({ coins: this.coins(), swingPercent: this.swingPercent() }));
  }

  has(address: string): boolean {
    return this.coins().some((coin) => coin.address === address);
  }

  add(coin: Pick<Coin, 'address' | 'symbol' | 'priceUsd'>): void {
    if (this.has(coin.address) || this.isFull()) return;
    this.coins.update((coins) => [
      ...coins,
      {
        address: coin.address,
        symbol: coin.symbol,
        addedAt: new Date(this.clock.now()).toISOString(),
        priceWhenAdded: coin.priceUsd,
        priceAtLastSwing: coin.priceUsd,
      },
    ]);
  }

  remove(address: string): void {
    this.coins.update((coins) => coins.filter((coin) => coin.address !== address));
  }

  markSeen(): void {
    this.unseen.set(0);
  }

  private compare(cards: CoinCard[]): void {
    const latest = new Map(cards.map((card) => [card.coin.address, card.coin]));
    const now = new Date(this.clock.now()).toISOString();
    const results = this.coins().map((watched) => {
      const coin = latest.get(watched.address);
      const named = coin ? { ...watched, symbol: coin.symbol } : watched;
      return follow(named, coin?.priceUsd ?? null, this.swingPercent(), now);
    });
    this.coins.set(results.map((result) => result.coin));

    const swings = results.flatMap((result) => result.swing ?? []);
    if (!swings.length) return;
    this.swings.update((before) => [...swings, ...before].slice(0, SWINGS_KEPT));
    this.unseen.update((count) => count + swings.length);
    for (const swing of swings) {
      this.desktop.show(
        `${swing.symbol} ${change(swing.change)}`,
        'A coin on your watchlist moved.',
      );
    }
  }
}
