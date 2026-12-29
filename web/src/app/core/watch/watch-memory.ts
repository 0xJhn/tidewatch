import { Injectable } from '@angular/core';
import { WatchedCoin } from './watched-coin';

const KEY = 'tidewatch.watchlist';

export interface Remembered {
  coins: WatchedCoin[];
  swingPercent: number;
}

/** Keeps the watchlist in this browser. Nobody else sees it. */
@Injectable({ providedIn: 'root' })
export class WatchMemory {
  load(): Remembered {
    const empty = { coins: [], swingPercent: 20 };
    try {
      const saved = JSON.parse(localStorage.getItem(KEY) ?? 'null') as Partial<Remembered> | null;
      return Array.isArray(saved?.coins) ? { ...empty, ...saved } : empty;
    } catch {
      return empty;
    }
  }

  save(state: Remembered): void {
    try {
      localStorage.setItem(KEY, JSON.stringify(state));
    } catch {
      // Storage can be full or switched off. The list then lasts until the page closes.
    }
  }
}
