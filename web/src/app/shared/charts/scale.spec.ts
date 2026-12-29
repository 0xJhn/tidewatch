import { areaPath, linear, nearest, smoothPath, thin, ticks } from './scale';

it('maps a range onto pixels, and copes with an empty range', () => {
  expect(linear([0, 10], [0, 100])(5)).toBe(50);
  expect(linear([3, 3], [7, 100])(3)).toBe(7);
});

it('picks round ticks that cover the largest value', () => {
  expect(ticks(870_000)).toEqual([0, 500_000, 1_000_000]);
  expect(ticks(0)).toEqual([0]);
  expect(ticks(0.00034).at(-1)).toBeGreaterThanOrEqual(0.00034);
});

it('finds the closest point', () => expect(nearest([0, 10, 20], 13)).toBe(1));

it('thins a list but keeps both ends', () => {
  const thinned = thin(
    Array.from({ length: 1000 }, (_, i) => i),
    50,
  );
  expect(thinned).toHaveLength(50);
  expect([thinned[0], thinned.at(-1)]).toEqual([0, 999]);
});

it('draws nothing for no points', () => {
  expect(smoothPath([])).toBe('');
  expect(areaPath('', [], 10)).toBe('');
});
