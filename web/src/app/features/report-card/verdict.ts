import { ReportHorizon } from '../../core/models';
import { Range, wilson } from '../../shared/format/wilson';

/** Fewer graded signals than this and a hit rate is mostly luck. */
export const ENOUGH = 30;

export interface Verdict {
  title: string;
  detail: string;
}

/** The API sends a hit rate as a percentage (contract: 12.5 = 12.5%). */
export const toShare = (percentage: number | null): number | null =>
  percentage === null ? null : percentage / 100;

export function likelyRange(horizon: ReportHorizon): Range | null {
  return wilson(horizon.right, horizon.signals);
}

export function judge(horizon: ReportHorizon): Verdict {
  const range = likelyRange(horizon);
  const baseline = toShare(horizon.baselineHitRate);
  if (!range || horizon.hitRate === null) {
    return { title: 'Not enough data yet', detail: 'No signal is old enough to grade.' };
  }
  if (horizon.signals < ENOUGH) {
    return {
      title: 'Too early to say',
      detail: `Only ${horizon.signals} graded. Below ${ENOUGH}, a score is mostly luck.`,
    };
  }
  if (baseline === null) {
    return { title: 'Nothing to compare with yet', detail: 'The simple method has no score.' };
  }
  if (range.low > baseline) {
    return {
      title: 'Better than sorting by volume',
      detail: 'The gap is bigger than luck explains.',
    };
  }
  if (range.high < baseline) {
    return { title: 'Worse than sorting by volume', detail: 'Sorting by volume did better here.' };
  }
  return { title: 'No clear difference', detail: 'The gap could be luck.' };
}
