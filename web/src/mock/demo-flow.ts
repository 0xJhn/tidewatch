import {
  Check,
  Coin,
  CoinCard,
  CoinFlow,
  CoinVerdict,
  CoinWallet,
  FlowAlert,
  FlowState,
  LaunchStage,
  Narrative,
  SetupRow,
  SignalType,
  Trade,
  TraderRow,
} from '../app/core/models';
import { DEMO_TOKENS, DemoToken, priceAt, priceChange, snapshotAt } from './demo-market';
import { DEMO_THEMES } from './demo-themes';
import { seeded } from './random';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const openedAt = Date.now();
const iso = (at: number) => new Date(at).toISOString();
const between = (seed: string, low: number, high: number) => low + seeded(seed) * (high - low);
const whole = (seed: string, low: number, high: number) => Math.round(between(seed, low, high));

const NAMES = ['Tidal', 'Marlow', 'Quietfin', 'Undertow', 'Saltbox', 'Harbor', 'Driftwood', 'Pike'];

const traders = Array.from({ length: 24 }, (_, i) => ({
  wallet: `${'WaveRiderDemoTrader'}${String.fromCharCode(65 + i)}`.padEnd(40, '7') + 'demo',
  name: NAMES[i] ?? null,
  xHandle: null,
  avatarUrl: null,
  kind: i % 3 === 1 ? ('Kol' as const) : ('Smart' as const),
}));

const check = (code: string, label: string, level: Check['level'], detail: string): Check => ({
  code,
  label,
  level,
  detail,
});

function checksOf(token: DemoToken): Check[] {
  const top = between(`top-${token.symbol}`, 0.08, 0.42);
  const launched = whole(`launched-${token.symbol}`, 1, 60);
  const liquidity = snapshotAt(token, openedAt).liquidityUsd ?? 0;
  const checks = [
    check(
      'top-holders',
      'Top 10 holders',
      top > 0.2 ? 'Warn' : 'Pass',
      `${Math.round(top * 100)}% of the supply sits with the ten biggest wallets`,
    ),
    check(
      'creator-record',
      "Creator's track record",
      launched > 30 ? 'Warn' : 'Pass',
      `Launched ${launched} coins before`,
    ),
    token.suspicion === 'High'
      ? check('wash-trading', 'Real volume', 'Fail', "GMGN marks this coin's volume as faked")
      : check('wash-trading', 'Real volume', 'Pass', 'No faked volume found by GMGN'),
    check('authority', 'Creator powers', 'Pass', "Can't make new coins or freeze yours"),
    check(
      'liquidity',
      'Liquidity',
      liquidity < 10_000 ? 'Fail' : liquidity < 50_000 ? 'Warn' : 'Pass',
      `$${Math.round(liquidity).toLocaleString('en-US')} in the pool`,
    ),
  ];
  const order = { Fail: 0, Warn: 1, Pass: 2 };
  return checks.sort((a, b) => order[a.level] - order[b.level]);
}

function verdictOf(checks: Check[]): CoinVerdict {
  if (checks.some((c) => c.level === 'Fail')) return 'Risky';
  return checks.filter((c) => c.level === 'Warn').length > 1 ? 'Careful' : 'Clean';
}

function toCoin(token: DemoToken, now: number): Coin {
  const market = snapshotAt(token, now);
  const some = (what: string, low: number, high: number) =>
    between(`${what}-${token.symbol}`, low, high);
  return {
    address: token.address,
    name: token.name,
    symbol: token.symbol,
    logoUrl: null,
    priceUsd: market.priceUsd,
    marketCapUsd: market.marketCapUsd,
    highestMarketCapUsd: (market.marketCapUsd ?? 0) * some('high', 1.1, 4),
    liquidityUsd: market.liquidityUsd,
    volumeUsd: market.volumeH1,
    buys: market.buysH1,
    sells: market.sellsH1,
    change5m: priceChange(token, now - 5 * MINUTE, now),
    change1h: market.priceChangeH1,
    holders: Math.round(some('holders', 120, 9000)),
    top10Share: some('top', 0.08, 0.42),
    smartWallets: Math.round(some('smart', 0, 14)),
    kolWallets: Math.round(some('kol', 0, 6)),
    snipers: Math.round(some('snipers', 0, 20)),
    bundledShare: some('bundled', 0, 0.2),
    insiderShare: some('insider', 0, 0.1),
    botShare: some('bot', 0.1, 0.5),
    freshWalletShare: some('fresh', 0, 0.1),
    rugRisk: some('rug', 0, 0.1),
    isWashTraded: token.suspicion === 'High',
    mintRevoked: true,
    freezeRevoked: true,
    sameImageCoins: 0,
    creator: traders[whole(`creator-${token.symbol}`, 0, 23)]!.wallet,
    creatorSoldOut: seeded(`sold-${token.symbol}`) > 0.5,
    creatorShare: 0,
    creatorCoins: Math.round(some('launched', 1, 60)),
    creatorGraduatedShare: 0.1,
    isCommunityTakeover: false,
    launchpad: 'Pump.fun',
    progress: 1,
    createdAt: iso(token.bornAt),
    xUrl: null,
    xFollowers: null,
    website: null,
    telegram: null,
    visitors: Math.round(some('visitors', 5, 900)),
  };
}

/** Which way watched wallets lean on a coin. It stays the same while the demo is open. */
function leaning(token: DemoToken): { state: FlowState; buyers: number; sellers: number } | null {
  const luck = seeded(`lean-${token.symbol}`);
  if (luck > 0.42) return null;
  if (luck < 0.1) return { state: 'Cluster', buyers: whole(`b-${token.symbol}`, 3, 7), sellers: 0 };
  if (luck < 0.17) return { state: 'Exit', buyers: 0, sellers: whole(`s-${token.symbol}`, 3, 5) };
  if (luck < 0.21) return { state: 'Split', buyers: 3, sellers: 3 };
  return { state: 'Mixed', buyers: 1, sellers: luck > 0.3 ? 1 : 0 };
}

const TRADES: Trade[] = DEMO_TOKENS.flatMap((token) => {
  const lean = leaning(token);
  if (!lean) return [];
  const start = whole(`who-${token.symbol}`, 0, traders.length - 1);
  return Array.from({ length: lean.buyers + lean.sellers }, (_, i) => {
    const seed = `trade-${token.symbol}-${i}`;
    const at = openedAt - between(seed, 0.5, 58) * MINUTE;
    const trader = traders[(start + i) % traders.length]!;
    const priceUsd = priceAt(token, at);
    return {
      id: seed,
      at: iso(at),
      wallet: trader.wallet,
      kind: trader.kind,
      side: i < lean.buyers ? ('Buy' as const) : ('Sell' as const),
      coinAddress: token.address,
      symbol: token.symbol,
      logoUrl: null,
      amountUsd: between(`${seed}-size`, 80, 4200),
      priceUsd,
      marketCapUsd: priceUsd * 1e9,
    };
  });
}).sort((a, b) => b.at.localeCompare(a.at));

const REASONS: Record<FlowState, (flow: CoinFlow) => string> = {
  Cluster: (flow) => `${flow.buyers} watched wallets bought, nobody sold`,
  Hype: (flow) => `${flow.kolBuyers} KOLs bought, smart money did not`,
  Split: (flow) => `${flow.buyers} watched wallets bought while ${flow.sellers} sold`,
  Exit: (flow) => `${flow.sellers} watched wallets are selling, none buying`,
  Mixed: () => 'Too few wallets to see a pattern',
};

function flowOf(token: DemoToken, now: number): CoinCard['flow'] {
  const lean = leaning(token);
  const trades = TRADES.filter((trade) => trade.coinAddress === token.address);
  const first = trades.at(-1);
  if (!lean || !first) return null;
  const count = (side: string, kind: string) =>
    trades.filter((trade) => trade.side === side && trade.kind === kind).length;
  const sum = (side: string) =>
    trades.filter((t) => t.side === side).reduce((total, t) => total + t.amountUsd, 0);
  const price = priceAt(token, now);
  const flow: CoinFlow = {
    address: token.address,
    symbol: token.symbol,
    logoUrl: null,
    smartBuyers: count('Buy', 'Smart'),
    kolBuyers: count('Buy', 'Kol'),
    smartSellers: count('Sell', 'Smart'),
    kolSellers: count('Sell', 'Kol'),
    buyers: lean.buyers,
    sellers: lean.sellers,
    boughtUsd: sum('Buy'),
    soldUsd: sum('Sell'),
    netUsd: sum('Buy') - sum('Sell'),
    averageBuyPrice: lean.buyers ? first.priceUsd : null,
    lastPriceUsd: price,
    marketCapUsd: price * 1e9,
    firstTradeAt: first.at,
    lastTradeAt: trades[0]!.at,
  };
  return { flow, state: lean.state, reason: REASONS[lean.state](flow) };
}

export function cardOf(token: DemoToken, now = Date.now()): CoinCard {
  const checks = checksOf(token);
  const theme = DEMO_THEMES.find((candidate) => candidate.slug === token.themeSlug);
  return {
    coin: toCoin(token, now),
    inspection: { verdict: verdictOf(checks), checks },
    theme: theme ? { slug: theme.slug, name: theme.name, icon: theme.icon } : null,
    flow: flowOf(token, now),
  };
}

export function boardOf(list: string) {
  const cards = DEMO_TOKENS.filter((token) => seeded(`${list}-${token.symbol}`) < 0.6)
    .map((token) => cardOf(token))
    .sort((a, b) => (b.coin.volumeUsd ?? 0) - (a.coin.volumeUsd ?? 0));
  return { asOf: iso(Date.now() - 12_000), coins: cards.slice(0, 60) };
}

export function launchesOf(stage: LaunchStage) {
  const progress = { new: [0.01, 0.4], graduating: [0.8, 0.99], graduated: [1, 1] }[stage];
  const board = boardOf(stage);
  return {
    ...board,
    coins: board.coins.slice(0, 25).map((card, i) => ({
      ...card,
      coin: {
        ...card.coin,
        progress: between(`${stage}-${i}`, progress[0]!, progress[1]!),
        createdAt: iso(openedAt - (stage === 'new' ? i + 1 : 20 + i * 7) * MINUTE),
      },
    })),
  };
}

export const tapeOf = (kind: string | null) =>
  TRADES.filter((trade) => !kind || trade.kind === kind).map((trade) => ({
    trade,
    trader: traders.find((trader) => trader.wallet === trade.wallet)!,
    verdict: verdictOf(checksOf(DEMO_TOKENS.find((t) => t.address === trade.coinAddress)!)),
  }));

export function setups(): SetupRow[] {
  return DEMO_TOKENS.map((token) => cardOf(token))
    .flatMap(({ flow, inspection }) => (flow ? { ...flow, verdict: inspection.verdict } : []))
    .sort((a, b) => b.flow.buyers + b.flow.sellers - a.flow.buyers - a.flow.sellers);
}

export const DEMO_ALERTS: FlowAlert[] = DEMO_TOKENS.flatMap((token, i) => {
  const state = leaning(token)?.state;
  if (state !== 'Cluster' && state !== 'Exit') return [];
  const at = openedAt - between(`alert-${token.symbol}`, 2, 500) * MINUTE;
  const start = priceAt(token, at);
  return {
    id: `alert-${i}`,
    at: iso(at),
    coinAddress: token.address,
    symbol: token.symbol,
    logoUrl: null,
    state,
    reason: flowOf(token, openedAt)?.reason ?? '',
    priceUsd: start,
    marketCapUsd: start * 1e9,
    outcomes: [15, 60, 360]
      .filter((minutes) => at + minutes * MINUTE < openedAt)
      .map((horizonMinutes) => {
        const change = priceChange(token, at, at + horizonMinutes * MINUTE);
        return {
          horizonMinutes,
          change,
          peak: Math.max(0, change) + 3,
          controlChange: 0.4,
          wasRight: state === 'Cluster' ? change > 0 : change < 0,
        };
      }),
  };
}).sort((a, b) => b.at.localeCompare(a.at));

export const scorecard = () =>
  (['Cluster', 'Exit'] as const).flatMap((state, i) =>
    [15, 60, 360].map((horizonMinutes, j) => ({
      state,
      horizonMinutes,
      graded: [84, 77, 41, 22, 19, 9][i * 3 + j]!,
      hitRate: [0.57, 0.54, 0.49, 0.61, 0.58, 0.56][i * 3 + j]!,
      medianChange: [2.1, 3.4, -1.2, -4.8, -6.1, -9.9][i * 3 + j]!,
      medianPeak: [6.2, 14.8, 21.5, 2.2, 3.9, 6.4][i * 3 + j]!,
      controlChange: [-0.6, -1.9, -4.4, -0.7, -1.5, -4.1][i * 3 + j]!,
    })),
  );

export function narratives(): Narrative[] {
  return DEMO_THEMES.map((theme) => {
    const rows = setups().filter(
      (row) => DEMO_TOKENS.find((t) => t.address === row.flow.address)?.themeSlug === theme.slug,
    );
    const sum = (read: (flow: CoinFlow) => number) =>
      rows.reduce((total, row) => total + read(row.flow), 0);
    const [buyers, sellers] = [sum((f) => f.buyers), sum((f) => f.sellers)];
    const mood = buyers > sellers + 1 ? 'MoneyIn' : sellers > buyers + 1 ? 'MoneyOut' : 'Quiet';
    return {
      slug: theme.slug,
      name: theme.name,
      icon: theme.icon,
      mood: mood as Narrative['mood'],
      summary: `${buyers} watched wallets buy, ${sellers} sell.`,
      buyers,
      sellers,
      netUsd: sum((f) => f.netUsd),
      netUsdBefore: between(`before-${theme.slug}`, -3000, 5000),
      volumeUsd: theme.size * 4,
      coins: rows.length,
      topCoins: rows.slice(0, 3).map(({ flow }) => ({
        address: flow.address,
        symbol: flow.symbol,
        logoUrl: null,
        buyers: flow.buyers,
        sellers: flow.sellers,
        netUsd: flow.netUsd,
        change1h: priceChange(
          DEMO_TOKENS.find((t) => t.address === flow.address)!,
          Date.now() - HOUR,
          Date.now(),
        ),
      })),
    };
  }).sort((a, b) => b.buyers - b.sellers - (a.buyers - a.sellers));
}

export const words = () =>
  ['otter', 'submarine', 'pancake', 'comet'].map((word, i) => ({
    word,
    coins: 14 - i * 3,
    coinsBefore: i,
    creators: 9 - i * 2,
    biggest: DEMO_TOKENS.slice(i, i + 1).map((token) => ({
      address: token.address,
      name: token.name,
      symbol: token.symbol,
      marketCapUsd: 42_000,
    })),
  }));

function rowOf(trader: (typeof traders)[number]): TraderRow {
  const own = TRADES.filter((trade) => trade.wallet === trader.wallet);
  const profitUsd = between(`profit-${trader.wallet}`, -4000, 26_000);
  const holdSeconds = whole(`hold-${trader.wallet}`, 40, 20_000);
  const winRate = between(`win-${trader.wallet}`, 0.3, 0.74);
  return {
    trader,
    stats: {
      profitUsd,
      profitShare: 0.12,
      winRate,
      coins: whole(`coins-${trader.wallet}`, 8, 220),
      bigWins: whole(`wins-${trader.wallet}`, 0, 9),
      bigLosses: whole(`losses-${trader.wallet}`, 0, 12),
      buys: 90,
      sells: 82,
      holdSeconds,
      checkedAt: iso(openedAt - 9 * MINUTE),
    },
    checks: [
      check(
        'edge',
        'Making money now',
        profitUsd > 0 ? 'Pass' : 'Fail',
        `${profitUsd > 0 ? 'Up' : 'Down'} $${Math.round(Math.abs(profitUsd)).toLocaleString('en-US')} in 7 days`,
      ),
      check(
        'pace',
        'Slow enough to follow',
        holdSeconds < 600 ? 'Warn' : 'Pass',
        `Holds a coin for about ${Math.max(1, Math.round(holdSeconds / 60))} minutes`,
      ),
    ],
    trades: own.length,
    coins: new Set(own.map((trade) => trade.coinAddress)).size,
    early: whole(`early-${trader.wallet}`, 0, 3),
    shared: whole(`shared-${trader.wallet}`, 3, 6),
    netUsd: own.reduce((sum, t) => sum + (t.side === 'Buy' ? t.amountUsd : -t.amountUsd), 0),
    lastTradeAt: own[0]?.at ?? null,
  };
}

export const traderRows = () =>
  traders
    .map(rowOf)
    .filter((row) => row.trades)
    .sort((a, b) => b.early - a.early);

export function traderOf(wallet: string) {
  const trader = traders.find((candidate) => candidate.wallet === wallet);
  return trader
    ? { row: rowOf(trader), trades: TRADES.filter((trade) => trade.wallet === wallet) }
    : null;
}

export const dossierOf = (token: DemoToken) => ({
  card: cardOf(token),
  trades: TRADES.filter((trade) => trade.coinAddress === token.address),
  alerts: DEMO_ALERTS.filter((alert) => alert.coinAddress === token.address),
});

const SIZES: Record<string, number> = {
  OneMinute: 1,
  FiveMinutes: 5,
  FifteenMinutes: 15,
  OneHour: 60,
  FourHours: 240,
};

export function chartOf(token: DemoToken, size: string) {
  const step = (SIZES[size] ?? 5) * MINUTE;
  const candles = Array.from({ length: 100 }, (_, i) => {
    const at = Date.now() - (99 - i) * step;
    const [open, close] = [priceAt(token, at - step), priceAt(token, at)];
    return {
      at: iso(at),
      open,
      close,
      high: Math.max(open, close),
      low: Math.min(open, close),
      volumeUsd: 1,
    };
  });
  return {
    candles,
    reading: {
      pattern: 'Uptrend',
      meaning: 'Climbing with normal dips.',
      trend: 0.1,
      belowHigh: 0.1,
    },
  };
}

export const walletsOf = (token: DemoToken, group: string): CoinWallet[] =>
  traders
    .filter((trader) => (group === 'Smart' || group === 'Kol' ? trader.kind === group : true))
    .filter((trader) => seeded(`${token.symbol}-${group}-${trader.wallet}`) < 0.5)
    .map((trader) => {
      const boughtUsd = between(`${token.symbol}-${trader.wallet}`, 100, 5000);
      const soldUsd = boughtUsd * between(`${trader.wallet}-${token.symbol}`, 0, 2.4);
      return {
        ...trader,
        tags: [],
        boughtUsd,
        soldUsd,
        holdingUsd: boughtUsd * 0.4,
        supplyShare: between(`${trader.wallet}${token.symbol}`, 0, 0.04),
        soldShare: 0.6,
        profitUsd: soldUsd + boughtUsd * 0.4 - boughtUsd,
        firstBuyAt: iso(openedAt - 3 * HOUR),
        lastActiveAt: iso(openedAt - HOUR),
      };
    });

export const creatorOf = (wallet: string) => ({
  wallet,
  launched: 12,
  graduated: 2,
  summary: 'Launched 12 coins: 2 graduated and 1 still have money in the pool. Best peak $840,000.',
  coins: DEMO_TOKENS.filter((token) => seeded(`${wallet}-${token.symbol}`) < 0.08).map(
    (token, i) => ({
      address: token.address,
      symbol: token.symbol,
      logoUrl: null,
      createdAt: iso(token.bornAt),
      graduated: i < 2,
      marketCapUsd: 4000 * (i + 1),
      highestMarketCapUsd: 840_000 / (i + 1),
      liquidityUsd: 3000,
    }),
  ),
});

const TYPES: SignalType[] = [
  'SmartMoneyBuy',
  'KolBuy',
  'PriceSpike',
  'AllTimeHigh',
  'CommunityTakeover',
  'CreatorClaim',
];

export const marketSignals = (type: string | null) =>
  DEMO_TOKENS.slice(0, 40)
    .map((token, i) => ({
      id: `signal-${i}`,
      at: iso(openedAt - (i * 1.7 + 0.5) * MINUTE),
      type: TYPES[whole(`type-${token.symbol}`, 0, TYPES.length - 1)]!,
      coinAddress: token.address,
      name: token.name,
      symbol: token.symbol,
      logoUrl: null,
      marketCapThenUsd: priceAt(token, openedAt - 20 * MINUTE) * 1e9,
      marketCapUsd: priceAt(token, Date.now()) * 1e9,
      times: whole(`times-${token.symbol}`, 1, 9),
    }))
    .filter((signal) => !type || signal.type === type);

export const calls = () =>
  DEMO_TOKENS.slice(4, 34).map((token, i) => {
    const caller = traders[i % 8]!;
    const at = openedAt - (i * 6 + 2) * MINUTE;
    const change = priceChange(token, at - HOUR, Date.now());
    return {
      call: {
        id: `call-${i}`,
        at: iso(at),
        wallet: caller.wallet,
        caller: caller.name ?? 'Someone',
        xHandle: null,
        avatarUrl: null,
        followers: whole(`followers-${caller.wallet}`, 40, 90_000),
        isKol: caller.kind === 'Kol',
        coinAddress: token.address,
        symbol: token.symbol,
        logoUrl: null,
        text: `A made-up post about ${token.name} for the demo.`,
        marketCapAtCallUsd: priceAt(token, at) * 1e9,
        marketCapUsd: priceAt(token, Date.now()) * 1e9,
        peakMultiple: 1 + Math.max(0, change) / 100 + seeded(`peak-${i}`),
        changeNow: change,
        holdingUsd: between(`holds-${i}`, 0, 2400),
        hasSold: seeded(`left-${i}`) < 0.3,
      },
      record: {
        calls: whole(`calls-${caller.wallet}`, 1, 30),
        medianPeak: between(`median-${caller.wallet}`, 1.05, 3.2),
        medianChangeNow: -12,
        doubled: 2,
        soldAfterCalling: 3,
      },
    };
  });

export const brief = () => {
  const rows = setups();
  return {
    asOf: iso(Date.now()),
    narratives: narratives().slice(0, 8),
    words: words(),
    buying: rows.filter((row) => row.state === 'Cluster' || row.state === 'Hype').slice(0, 8),
    leaving: rows.filter((row) => row.state === 'Exit' || row.state === 'Split').slice(0, 8),
    earlyTraders: traderRows().slice(0, 8),
    scorecard: scorecard(),
  };
};

const FEEDS = ['Smart money trades', 'KOL trades', 'Trending coins', 'Launches', 'Public calls'];

export const flowStatus = () => ({
  source: {
    hasKey: true,
    lastAnswerAt: iso(Date.now() - 4000),
    pausedUntil: null,
    problem: null,
    message: null,
    planLimit: 5,
    planRemaining: 3,
  },
  feeds: FEEDS.map((name, i) => ({
    name,
    lastRunAt: iso(Date.now() - (i * 7 + 3) * 1000),
    lastFound: 20 + i * 11,
    lastError: null,
  })),
});
