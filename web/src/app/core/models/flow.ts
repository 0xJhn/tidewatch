import { Page } from './common';

/** Everything the flow service answers. `null` always means unknown, never zero. */
export type CheckLevel = 'Pass' | 'Warn' | 'Fail';
export type CoinVerdict = 'Unknown' | 'Clean' | 'Careful' | 'Risky';
export type WalletKind = 'Smart' | 'Kol';
export type TradeSide = 'Buy' | 'Sell';
export type FlowState = 'Cluster' | 'Hype' | 'Split' | 'Exit' | 'Mixed';
export type NarrativeMood = 'MoneyIn' | 'MoneyOut' | 'Quiet';
export type CoinList = '5m' | '1h' | '6h' | '24h' | 'searched';
export type LaunchStage = 'new' | 'graduating' | 'graduated';
export type WalletGroup = 'Smart' | 'Kol' | 'Winners' | 'Holders';
export type CandleSize = 'OneMinute' | 'FiveMinutes' | 'FifteenMinutes' | 'OneHour' | 'FourHours';
export type SignalType =
  'SmartMoneyBuy' | 'KolBuy' | 'PriceSpike' | 'AllTimeHigh' | 'CommunityTakeover' | 'CreatorClaim';

export interface Check {
  code: string;
  label: string;
  level: CheckLevel;
  detail: string;
}

export interface Coin {
  address: string;
  name: string;
  symbol: string;
  logoUrl: string | null;
  priceUsd: number | null;
  marketCapUsd: number | null;
  highestMarketCapUsd: number | null;
  liquidityUsd: number | null;
  volumeUsd: number | null;
  buys: number | null;
  sells: number | null;
  change5m: number | null;
  change1h: number | null;
  holders: number | null;
  top10Share: number | null;
  smartWallets: number | null;
  kolWallets: number | null;
  snipers: number | null;
  bundledShare: number | null;
  insiderShare: number | null;
  botShare: number | null;
  freshWalletShare: number | null;
  rugRisk: number | null;
  isWashTraded: boolean | null;
  mintRevoked: boolean | null;
  freezeRevoked: boolean | null;
  sameImageCoins: number | null;
  creator: string | null;
  creatorSoldOut: boolean | null;
  creatorShare: number | null;
  creatorCoins: number | null;
  creatorGraduatedShare: number | null;
  isCommunityTakeover: boolean | null;
  launchpad: string | null;
  /** How full the launch curve is: 1 means it graduated. */
  progress: number | null;
  createdAt: string | null;
  xUrl: string | null;
  xFollowers: number | null;
  website: string | null;
  telegram: string | null;
  visitors: number | null;
}

/** What the watched wallets did with one coin during a window. */
export interface CoinFlow {
  address: string;
  symbol: string;
  logoUrl: string | null;
  smartBuyers: number;
  kolBuyers: number;
  smartSellers: number;
  kolSellers: number;
  buyers: number;
  sellers: number;
  boughtUsd: number;
  soldUsd: number;
  netUsd: number;
  averageBuyPrice: number | null;
  lastPriceUsd: number;
  marketCapUsd: number | null;
  firstTradeAt: string;
  lastTradeAt: string;
}

export interface CoinCard {
  coin: Coin;
  inspection: { verdict: CoinVerdict; checks: Check[] };
  theme: { slug: string; name: string; icon: string | null } | null;
  flow: { flow: CoinFlow; state: FlowState; reason: string } | null;
}

export interface CoinBoard {
  asOf: string | null;
  coins: CoinCard[];
}

export interface Trade {
  id: string;
  at: string;
  wallet: string;
  kind: WalletKind;
  side: TradeSide;
  coinAddress: string;
  symbol: string;
  logoUrl: string | null;
  amountUsd: number;
  priceUsd: number;
  marketCapUsd: number | null;
}

export interface AlertOutcome {
  horizonMinutes: number;
  change: number | null;
  peak: number | null;
  controlChange: number | null;
  wasRight: boolean | null;
}

export interface FlowAlert {
  id: string;
  at: string;
  coinAddress: string;
  symbol: string;
  logoUrl: string | null;
  state: FlowState;
  reason: string;
  priceUsd: number;
  marketCapUsd: number | null;
  outcomes: AlertOutcome[];
}

export interface CoinDossier {
  card: CoinCard;
  trades: Trade[];
  alerts: FlowAlert[];
}

export interface Candle {
  at: string;
  open: number;
  high: number;
  low: number;
  close: number;
  volumeUsd: number;
}

export interface CoinChart {
  candles: Candle[];
  reading: { pattern: string; meaning: string; trend: number; belowHigh: number } | null;
}

export interface CoinWallet {
  wallet: string;
  name: string | null;
  xHandle: string | null;
  avatarUrl: string | null;
  tags: string[];
  boughtUsd: number;
  soldUsd: number;
  holdingUsd: number | null;
  supplyShare: number | null;
  soldShare: number | null;
  profitUsd: number | null;
  firstBuyAt: string | null;
  lastActiveAt: string | null;
}

export interface CreatedCoin {
  address: string;
  symbol: string;
  logoUrl: string | null;
  createdAt: string | null;
  graduated: boolean;
  marketCapUsd: number | null;
  highestMarketCapUsd: number | null;
  liquidityUsd: number | null;
}

export interface CreatorRecord {
  wallet: string;
  launched: number;
  graduated: number;
  summary: string;
  coins: CreatedCoin[];
}

export interface TraderTag {
  wallet: string;
  name: string | null;
  xHandle: string | null;
  avatarUrl: string | null;
  /** Null for a wallet TideWatch does not watch. */
  kind: WalletKind | null;
}

export interface TraderStats {
  profitUsd: number | null;
  profitShare: number | null;
  winRate: number | null;
  coins: number;
  bigWins: number;
  bigLosses: number;
  buys: number;
  sells: number;
  holdSeconds: number | null;
  checkedAt: string;
}

export interface TraderRow {
  trader: TraderTag;
  stats: TraderStats | null;
  checks: Check[];
  trades: number;
  coins: number;
  /** Of the `shared` coins, how many it bought before most other watched wallets. */
  early: number;
  shared: number;
  netUsd: number;
  lastTradeAt: string | null;
}

export interface TraderProfile {
  row: TraderRow;
  trades: Trade[];
}

export interface TapeRow {
  trade: Trade;
  trader: TraderTag;
  verdict: CoinVerdict;
}

export interface SetupRow {
  flow: CoinFlow;
  state: FlowState;
  reason: string;
  verdict: CoinVerdict;
}

export interface NarrativeCoin {
  address: string;
  symbol: string;
  logoUrl: string | null;
  buyers: number;
  sellers: number;
  netUsd: number;
  change1h: number | null;
}

export interface Narrative {
  slug: string;
  name: string;
  icon: string | null;
  mood: NarrativeMood;
  summary: string;
  buyers: number;
  sellers: number;
  netUsd: number;
  netUsdBefore: number;
  volumeUsd: number;
  coins: number;
  topCoins: NarrativeCoin[];
}

export interface WordWave {
  word: string;
  coins: number;
  coinsBefore: number;
  creators: number;
  biggest: { address: string; name: string; symbol: string; marketCapUsd: number | null }[];
}

export interface ScoreLine {
  state: FlowState;
  horizonMinutes: number;
  graded: number;
  hitRate: number | null;
  medianChange: number | null;
  medianPeak: number | null;
  controlChange: number | null;
}

export interface MarketSignal {
  id: string;
  at: string;
  type: SignalType;
  coinAddress: string;
  name: string;
  symbol: string;
  logoUrl: string | null;
  marketCapThenUsd: number | null;
  marketCapUsd: number | null;
  times: number;
}

export interface CallRow {
  call: {
    id: string;
    at: string;
    wallet: string;
    caller: string;
    xHandle: string | null;
    avatarUrl: string | null;
    followers: number;
    isKol: boolean;
    coinAddress: string;
    symbol: string;
    logoUrl: string | null;
    text: string | null;
    marketCapAtCallUsd: number | null;
    marketCapUsd: number | null;
    /** The highest price since the call: 2 means it doubled at some point. */
    peakMultiple: number | null;
    changeNow: number | null;
    holdingUsd: number | null;
    hasSold: boolean;
  };
  record: {
    calls: number;
    medianPeak: number | null;
    medianChangeNow: number | null;
    doubled: number;
    soldAfterCalling: number;
  };
}

export interface Brief {
  asOf: string;
  narratives: Narrative[];
  words: WordWave[];
  buying: SetupRow[];
  leaving: SetupRow[];
  earlyTraders: TraderRow[];
  scorecard: ScoreLine[];
}

export interface FeedRun {
  name: string;
  lastRunAt: string | null;
  lastFound: number;
  lastError: string | null;
}

export interface FlowStatus {
  source: {
    hasKey: boolean;
    lastAnswerAt: string | null;
    pausedUntil: string | null;
    problem: string | null;
    message: string | null;
    planLimit: number | null;
    planRemaining: number | null;
  };
  feeds: FeedRun[];
}

export type AlertPage = Page<FlowAlert>;
