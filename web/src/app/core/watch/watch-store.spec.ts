import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable, of } from 'rxjs';
import { aCard } from '../../../testing/flow-fakes';
import { CoinsApi } from '../api/coins-api';
import { Clock } from '../clock';
import { DesktopNotice } from '../desktop-notice';
import { CoinCard } from '../models';
import { Remembered, WatchMemory } from './watch-memory';
import { WatchStore } from './watch-store';
import { WatchedCoin, follow } from './watched-coin';

const watched = (part: Partial<WatchedCoin> = {}): WatchedCoin => ({
  address: 'coin',
  symbol: 'COIN',
  addedAt: '',
  priceWhenAdded: 100,
  priceAtLastSwing: 100,
  ...part,
});

describe('follow', () => {
  it('stays quiet until the price has moved far enough', () => {
    expect(follow(watched(), 119, 20, '').swing).toBeNull();
    expect(follow(watched(), 81, 20, '').swing).toBeNull();
  });

  it('reports a swing either way and measures the next one from there', () => {
    const up = follow(watched(), 130, 20, 'now');
    expect(up.swing).toMatchObject({ symbol: 'COIN', at: 'now', priceUsd: 130 });
    expect(up.swing?.change).toBeCloseTo(30);
    expect(follow(up.coin, 140, 20, '').swing).toBeNull();
    expect(follow(up.coin, 100, 20, '').swing?.change).toBeCloseTo(-23.08);
    expect(up.coin.priceWhenAdded).toBe(100);
  });

  it('takes the first known price as the start, without calling it a swing', () => {
    const start = follow(watched({ priceWhenAdded: null, priceAtLastSwing: null }), 5, 20, '');
    expect(start.swing).toBeNull();
    expect(start.coin).toMatchObject({ priceWhenAdded: 5, priceAtLastSwing: 5 });
  });

  it('ignores a missing or zero price', () => {
    expect(follow(watched(), null, 20, '')).toEqual({ coin: watched(), swing: null });
    expect(follow(watched(), 0, 20, '').swing).toBeNull();
  });
});

describe('WatchStore', () => {
  const tick = signal(0);
  let price = 100;
  let asked: string[][] = [];
  let saved: Remembered | undefined;
  let shown: string[] = [];

  function setup(coins: WatchedCoin[]) {
    price = 100;
    asked = [];
    shown = [];
    const providers = [
      { provide: Clock, useValue: { now: () => Date.UTC(2026, 11, 29), every: () => tick } },
      { provide: DesktopNotice, useValue: { show: (title: string) => shown.push(title) } },
      {
        provide: WatchMemory,
        useValue: {
          load: () => ({ coins, swingPercent: 20 }),
          save: (state: Remembered) => (saved = state),
        },
      },
      {
        provide: CoinsApi,
        useValue: {
          watched: (addresses: string[]): Observable<CoinCard[]> => {
            asked.push(addresses);
            return of(
              addresses.map((address) => aCard({ address, symbol: 'NEW', priceUsd: price })),
            );
          },
        },
      },
    ];
    TestBed.configureTestingModule({ providers });
    return TestBed.inject(WatchStore);
  }

  const settle = async () => {
    TestBed.tick();
    await TestBed.inject(WatchStore).resource.value();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  };

  it('asks for nothing while the list is empty', async () => {
    const store = setup([]);
    await settle();
    expect(asked).toEqual([]);
    expect(store.cards()).toEqual([]);
  });

  it('counts and announces a swing, and remembers the new starting point', async () => {
    const store = setup([watched()]);
    await settle();
    expect(store.unseen()).toBe(0);
    price = 150;
    tick.update((n) => n + 1);
    await settle();
    expect([store.unseen(), store.swings().length, shown]).toEqual([1, 1, ['NEW +50.0%']]);
    expect(saved?.coins[0]?.priceAtLastSwing).toBe(150);
    store.markSeen();
    expect(store.unseen()).toBe(0);
  });

  it('adds a coin once, keeps to the maximum and removes it again', () => {
    const store = setup(Array.from({ length: 19 }, (_, i) => watched({ address: `${i}` })));
    const add = (address: string) => store.add({ address, symbol: 'X', priceUsd: 1 });
    add('0');
    add('a');
    add('b');
    expect([store.coins().length, store.has('a'), store.has('b')]).toEqual([20, true, false]);
    store.remove('a');
    expect(store.has('a')).toBe(false);
  });
});
