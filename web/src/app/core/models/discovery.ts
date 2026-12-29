export interface Snapshot {
  takenAt: string;
  tokenAddress: string;
  poolAddress: string | null;
  priceUsd: number;
  liquidityUsd: number | null;
  marketCapUsd: number | null;
  volumeH1: number;
  volumeH24: number;
  buysH1: number;
  sellsH1: number;
  priceChangeH1: number | null;
  priceChangeH24: number | null;
  pairCreatedAt: string | null;
}

export type TokenSort =
  | 'Name'
  | 'Price'
  | 'ChangeH1'
  | 'ChangeH24'
  | 'VolumeH1'
  | 'VolumeH24'
  | 'Trades'
  | 'Liquidity'
  | 'MarketCap'
  | 'Age';

export interface TokenOrder {
  key: TokenSort;
  descending: boolean;
}

export interface Token {
  address: string;
  name: string;
  symbol: string;
  description: string | null;
  imageUrl: string | null;
  url: string;
  themeHint: string | null;
  pairCreatedAt: string | null;
  firstSeenAt: string;
  lastSeenAt: string;
  latest: Snapshot | null;
}

export interface SourceStatus {
  name: string;
  lastRunAt: string | null;
  lastFound: number;
  lastError: string | null;
}

export interface DiscoveryStatus {
  trackedTokens: number;
  lastRefreshAt: string | null;
  lastError: string | null;
  sources: SourceStatus[];
}
