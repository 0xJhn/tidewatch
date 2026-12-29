/** A coin you keep an eye on, and the price its next swing is measured from. */
export interface WatchedCoin {
  address: string;
  symbol: string;
  addedAt: string;
  priceWhenAdded: number | null;
  priceAtLastSwing: number | null;
}

export interface Swing {
  address: string;
  symbol: string;
  at: string;
  change: number;
  priceUsd: number;
}

/** Moves the reference along whenever the price has swung far enough, and says so. */
export function follow(
  coin: WatchedCoin,
  priceUsd: number | null,
  swingPercent: number,
  now: string,
): { coin: WatchedCoin; swing: Swing | null } {
  if (!priceUsd) return { coin, swing: null };
  if (!coin.priceAtLastSwing) {
    return {
      coin: {
        ...coin,
        priceWhenAdded: coin.priceWhenAdded ?? priceUsd,
        priceAtLastSwing: priceUsd,
      },
      swing: null,
    };
  }
  const change = (priceUsd / coin.priceAtLastSwing - 1) * 100;
  if (Math.abs(change) < swingPercent) return { coin, swing: null };
  return {
    coin: { ...coin, priceAtLastSwing: priceUsd },
    swing: { address: coin.address, symbol: coin.symbol, at: now, change, priceUsd },
  };
}
