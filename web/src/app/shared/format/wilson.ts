export interface Range {
  low: number;
  high: number;
}

const Z = 1.96;

/** 95% Wilson interval for `right` out of `total`: honest even when `total` is tiny. */
export function wilson(right: number, total: number): Range | null {
  if (total <= 0) return null;
  const rate = right / total;
  const spread = Z * Math.sqrt((rate * (1 - rate)) / total + (Z * Z) / (4 * total * total));
  const centre = rate + (Z * Z) / (2 * total);
  const scale = 1 + (Z * Z) / total;
  return {
    low: Math.max(0, (centre - spread) / scale),
    high: Math.min(1, (centre + spread) / scale),
  };
}
