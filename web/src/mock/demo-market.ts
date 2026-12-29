import { Snapshot, Suspicion, TrustFlag } from '../app/core/models';
import { DEMO_THEMES } from './demo-themes';
import { drift, seeded } from './random';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;

export interface DemoToken {
  address: string;
  name: string;
  symbol: string;
  themeSlug: string;
  normalVolume: number;
  startPrice: number;
  bornAt: number;
  suspicion: Suspicion;
  flags: TrustFlag[];
}

const ALPHABET = '123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz';
const addressOf = (seed: string) =>
  Array.from(
    { length: 40 },
    (_, i) => ALPHABET[Math.floor(seeded(`${seed}#${i}`) * ALPHABET.length)],
  ).join('') + 'demo';

const FLAGS: TrustFlag[] = [
  {
    code: 'repeat-traders',
    label: 'Few wallets, many trades',
    detail: '9.2 trades per trader in the last hour',
  },
  {
    code: 'thin-liquidity',
    label: 'Volume dwarfs liquidity',
    detail: 'Hourly volume is 14x the money in the pool',
  },
  {
    code: 'even-trades',
    label: 'Buys and sells match too well',
    detail: '412 buys against 409 sells',
  },
];

function judge(symbol: string): { suspicion: Suspicion; flags: TrustFlag[] } {
  const luck = seeded(`trust-${symbol}`);
  if (luck < 0.13) return { suspicion: 'High', flags: FLAGS };
  if (luck < 0.34) return { suspicion: 'Medium', flags: [FLAGS[Math.floor(luck * 100) % 3]!] };
  return { suspicion: 'Low', flags: [] };
}

const openedAt = Date.now();

export const DEMO_TOKENS: DemoToken[] = DEMO_THEMES.flatMap((theme) =>
  theme.coins.split(',').map((coin, rank) => {
    const [symbol = '', name = ''] = coin.split(':');
    return {
      address: addressOf(symbol),
      name,
      symbol,
      themeSlug: theme.slug,
      normalVolume: (theme.size * (0.5 + seeded(`size-${symbol}`))) / (rank + 1.6),
      startPrice: 10 ** (-6 + seeded(`price-${symbol}`) * 5),
      bornAt: openedAt - (3 + seeded(`age-${symbol}`) ** 3 * 2400) * HOUR,
      ...judge(symbol),
    };
  }),
);

/** How busy a whole theme is: 1 is its normal hour. */
function themeMood(slug: string, at: number): number {
  const period = (7 + seeded(`period-${slug}`) * 9) * HOUR;
  return Math.exp(0.75 * drift(slug, at, period) + 0.06 * drift(`${slug}-fast`, at, 4 * MINUTE));
}

export function volumeAt(token: DemoToken, at: number): number {
  // One coin that sometimes carries its theme on its own.
  const solo = token.symbol === 'LINE' ? 5 : 1;
  const own = Math.exp(
    0.5 * drift(token.symbol, at, 5 * HOUR) + 0.05 * drift(`${token.symbol}-fast`, at, MINUTE),
  );
  return token.normalVolume * solo * own * themeMood(token.themeSlug, at);
}

export function priceAt(token: DemoToken, at: number): number {
  // Prices follow volume with a delay, so the demo's early signals sometimes pay off.
  const mood = themeMood(token.themeSlug, at - 1.5 * HOUR);
  const own =
    0.22 * drift(`${token.symbol}-price`, at, 9 * HOUR) +
    0.012 * drift(`${token.symbol}-tick`, at, 2 * MINUTE);
  return token.startPrice * mood ** 0.35 * Math.exp(own);
}

export function priceChange(token: DemoToken, from: number, to: number): number {
  return (priceAt(token, to) / priceAt(token, from) - 1) * 100;
}

export function snapshotAt(token: DemoToken, at: number): Snapshot {
  const volumeH1 = volumeAt(token, at);
  const priceUsd = priceAt(token, at);
  const thin = token.suspicion === 'High' ? 0.07 : 0.8 + seeded(`pool-${token.symbol}`) * 3;
  const trades = Math.round(volumeH1 / (60 + seeded(`trade-${token.symbol}`) * 200));
  return {
    takenAt: new Date(at).toISOString(),
    tokenAddress: token.address,
    poolAddress: null,
    priceUsd,
    liquidityUsd: token.normalVolume * thin,
    marketCapUsd: priceUsd * 1e9,
    volumeH1,
    volumeH24: volumeH1 * (14 + seeded(`day-${token.symbol}`) * 12),
    buysH1: Math.round(trades * (0.5 + 0.06 * drift(`${token.symbol}-side`, at, HOUR))),
    sellsH1: Math.round(trades * 0.48),
    priceChangeH1: priceChange(token, at - HOUR, at),
    priceChangeH24: priceChange(token, at - 24 * HOUR, at),
    pairCreatedAt: new Date(token.bornAt).toISOString(),
  };
}
