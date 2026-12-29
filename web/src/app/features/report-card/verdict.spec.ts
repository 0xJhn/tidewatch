import { ReportHorizon } from '../../core/models';
import { judge } from './verdict';

const horizon = (
  signals: number,
  right: number,
  baselineHitRate: number | null,
): ReportHorizon => ({
  horizonHours: 1,
  signals,
  right,
  hitRate: signals ? (100 * right) / signals : null,
  medianPriceChange: 1,
  baselineHitRate,
  baselineMedianPriceChange: 0,
});

describe('judge', () => {
  it.each([
    ['nothing graded', horizon(0, 0, null), 'Not enough data yet'],
    ['a perfect score on a handful', horizon(5, 5, 10), 'Too early to say'],
    ['no baseline', horizon(40, 30, null), 'Nothing to compare with yet'],
    ['a small lead', horizon(40, 22, 50), 'No clear difference'],
    ['a clear lead', horizon(200, 140, 50), 'Better than sorting by volume'],
    ['a clear loss', horizon(200, 60, 50), 'Worse than sorting by volume'],
  ])('is honest about %s', (_, input, title) => expect(judge(input).title).toBe(title));
});
