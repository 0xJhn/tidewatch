export interface Dot {
  x: number;
  y: number;
}

export function linear(from: [number, number], to: [number, number]): (value: number) => number {
  const span = from[1] - from[0];
  return (value) => (span === 0 ? to[0] : to[0] + ((value - from[0]) / span) * (to[1] - to[0]));
}

export function linePath(dots: Dot[]): string {
  return dots.map((dot, i) => `${i ? 'L' : 'M'}${dot.x.toFixed(1)} ${dot.y.toFixed(1)}`).join('');
}

/** A curve through every dot that never overshoots them (monotone in x). */
export function smoothPath(dots: Dot[]): string {
  const first = dots[0];
  if (!first) return '';
  let path = `M${first.x.toFixed(1)} ${first.y.toFixed(1)}`;
  for (let i = 1; i < dots.length; i++) {
    const a = dots[i - 1]!;
    const b = dots[i]!;
    const middle = ((a.x + b.x) / 2).toFixed(1);
    path += `C${middle} ${a.y.toFixed(1)} ${middle} ${b.y.toFixed(1)} ${b.x.toFixed(1)} ${b.y.toFixed(1)}`;
  }
  return path;
}

/** Closes a line down to `floor` so it can be filled. */
export function areaPath(line: string, dots: Dot[], floor: number): string {
  const first = dots[0];
  const last = dots.at(-1);
  return first && last
    ? `${line}L${last.x.toFixed(1)} ${floor}L${first.x.toFixed(1)} ${floor}Z`
    : '';
}

/** Two or three round axis values from zero up to at least `max`. */
export function ticks(max: number): number[] {
  if (max <= 0) return [0];
  const rough = max / 2;
  const power = 10 ** Math.floor(Math.log10(rough));
  const step =
    [1, 1.5, 2, 2.5, 3, 4, 5, 7.5, 10].map((n) => n * power).find((n) => n >= rough) ?? rough;
  return [0, step, step * 2];
}

export function nearest(values: number[], target: number): number {
  let best = 0;
  values.forEach((value, i) => {
    if (Math.abs(value - target) < Math.abs(values[best]! - target)) best = i;
  });
  return best;
}

/** At most `most` evenly spaced items, always keeping the first and the last. */
export function thin<T>(items: T[], most: number): T[] {
  if (items.length <= most) return items;
  return Array.from(
    { length: most },
    (_, i) => items[Math.floor((i * (items.length - 1)) / (most - 1))]!,
  );
}
