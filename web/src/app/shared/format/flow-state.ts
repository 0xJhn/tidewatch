import { CoinVerdict, FlowState, NarrativeMood, SignalType, WalletKind } from '../../core/models';

/** Word, meaning and colour of a state. The word always shows, so colour is never the only sign. */
export interface StateInfo {
  label: string;
  meaning: string;
  /** Name of a colour token. */
  tone: string;
  glyph: string;
}

export const FLOW_STATES: Readonly<Record<FlowState, StateInfo>> = {
  Cluster: {
    label: 'Cluster buy',
    meaning: 'Several smart wallets bought the same coin within a short time.',
    tone: 'up',
    glyph: '▲',
  },
  Hype: {
    label: 'KOL hype',
    meaning: 'Well-known traders are buying, smart money is not. Their followers may be the exit.',
    tone: 'warn',
    glyph: '◆',
  },
  Split: {
    label: 'Split',
    meaning: 'One group buys while the other sells. Often one side is selling to the other.',
    tone: 'warn',
    glyph: '◐',
  },
  Exit: {
    label: 'Exit',
    meaning: 'Several watched wallets are selling and hardly anyone is buying.',
    tone: 'down',
    glyph: '▼',
  },
  Mixed: {
    label: 'Mixed',
    meaning: 'No clear pattern in what watched wallets do.',
    tone: 'ink-3',
    glyph: '•',
  },
};

export const VERDICTS: Readonly<Record<CoinVerdict, StateInfo>> = {
  Clean: {
    label: 'Clean',
    meaning: 'No serious warnings found. That is not a promise.',
    tone: 'up',
    glyph: '✓',
  },
  Careful: {
    label: 'Careful',
    meaning: 'Two or more things look off.',
    tone: 'warn',
    glyph: '!',
  },
  Risky: {
    label: 'Risky',
    meaning: 'At least one thing that often ends badly.',
    tone: 'down',
    glyph: '✕',
  },
  Unknown: {
    label: 'Unknown',
    meaning: 'Too little is known to judge. Open the coin to check it.',
    tone: 'ink-3',
    glyph: '?',
  },
};

export const MOODS: Readonly<Record<NarrativeMood, StateInfo>> = {
  MoneyIn: {
    label: 'Money in',
    meaning: 'More watched wallets buy than sell.',
    tone: 'up',
    glyph: '▲',
  },
  MoneyOut: {
    label: 'Money out',
    meaning: 'More watched wallets sell than buy.',
    tone: 'down',
    glyph: '▼',
  },
  Quiet: {
    label: 'Quiet',
    meaning: 'Watched wallets hardly touch it.',
    tone: 'ink-3',
    glyph: '•',
  },
};

export const WALLET_KINDS: Readonly<Record<WalletKind | 'None', string>> = {
  Smart: 'Smart money',
  Kol: 'KOL',
  None: 'Not watched',
};

export const SIGNAL_TYPES: Readonly<Record<SignalType, string>> = {
  SmartMoneyBuy: 'Smart money bought',
  KolBuy: 'KOL bought',
  PriceSpike: 'Price jumped',
  AllTimeHigh: 'New all-time high',
  CommunityTakeover: 'Community took over',
  CreatorClaim: 'Creator took fees',
};
