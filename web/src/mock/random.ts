/** A repeatable number from 0 to 1 for a seed text, so the demo looks the same after a reload. */
export function seeded(seed: string): number {
  let hash = 2166136261;
  for (const char of seed) hash = Math.imul(hash ^ char.charCodeAt(0), 16777619);
  hash = Math.imul(hash ^ (hash >>> 15), 2246822507);
  return ((hash ^ (hash >>> 13)) >>> 0) / 4294967296;
}

/** Smooth noise around zero (about -1 to 1) that repeats exactly for the same seed and time. */
export function drift(seed: string, at: number, periodMs: number): number {
  const phase = seeded(seed) * Math.PI * 2;
  const turn = (at / periodMs) * Math.PI * 2;
  return (
    (Math.sin(turn + phase) +
      0.6 * Math.sin(turn * 2.3 + phase * 3) +
      0.4 * Math.sin(turn * 5.1 + phase * 7)) /
    2
  );
}
