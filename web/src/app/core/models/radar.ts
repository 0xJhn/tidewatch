import { Suspicion, TrustFlag } from './common';

export type Stage = 'Early' | 'Heating' | 'Steady' | 'Fading' | 'OneCoin' | 'Quiet';

export interface ThemeRow {
  slug: string;
  name: string;
  icon: string | null;
  stage: Stage;
  reason: string;
  rawVolumeH1: number;
  trustedVolumeH1: number;
  normalVolumeH1: number;
  growth: number | null;
  tokensRising: number;
  tokenCount: number;
  newTokensH24: number;
  topTokenShare: number;
  medianPriceChangeH1: number | null;
  sparkline: number[];
}

export interface RadarView {
  asOf: string;
  isLive: boolean;
  tokensTracked: number;
  rawVolumeH1: number;
  trustedVolumeH1: number;
  themes: ThemeRow[];
}

export interface HistoryPoint {
  at: string;
  rawVolumeH1: number;
  trustedVolumeH1: number;
  growth: number | null;
  stage: Stage;
}

export interface ThemeToken {
  address: string;
  name: string;
  symbol: string;
  imageUrl: string | null;
  url: string;
  priceUsd: number;
  volumeH1: number;
  liquidityUsd: number | null;
  marketCapUsd: number | null;
  priceChangeH1: number | null;
  priceChangeH24: number | null;
  ageHours: number | null;
  suspicion: Suspicion;
  flags: TrustFlag[];
}

export interface ThemeDetail extends ThemeRow {
  asOf: string;
  history: HistoryPoint[];
  tokens: ThemeToken[];
}

export interface VolumeSample {
  at: string;
  rawVolumeH1: number;
  trustedVolumeH1: number;
}

export interface Timeline {
  from: string | null;
  to: string | null;
  points: number;
}

export interface SignalOutcome {
  horizonHours: number;
  medianPriceChange: number;
  wasRight: boolean;
}

/** A theme changing stage. Named StageSignal so it can't be confused with an Angular signal. */
export interface StageSignal {
  id: string;
  at: string;
  themeSlug: string;
  themeName: string;
  icon: string | null;
  from: Stage;
  to: Stage;
  reason: string;
  outcomes: SignalOutcome[];
}

export interface ReportHorizon {
  horizonHours: number;
  signals: number;
  right: number;
  hitRate: number | null;
  medianPriceChange: number | null;
  baselineHitRate: number | null;
  baselineMedianPriceChange: number | null;
}

export interface ReportCard {
  graded: number;
  pending: number;
  horizons: ReportHorizon[];
}
