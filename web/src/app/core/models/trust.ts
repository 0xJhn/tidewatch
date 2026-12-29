import { Suspicion, TrustFlag } from './common';

export interface TrustScore {
  tokenAddress: string;
  suspicion: Suspicion;
  trustedShare: number;
  flags: TrustFlag[];
  uniqueTradersH1: number | null;
  deepCheckedAt: string | null;
  scoredAt: string;
}

export interface TrustStatus {
  scored: number;
  low: number;
  medium: number;
  high: number;
  lastDeepCheckAt: string | null;
  lastError: string | null;
}
