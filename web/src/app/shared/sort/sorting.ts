import { signal } from '@angular/core';

export interface Order<K extends string = string> {
  key: K;
  descending: boolean;
}

type Sortable = string | number | null | undefined;

/** What each sortable column of a table compares. */
export type Columns<T, K extends string = string> = Record<K, (row: T) => Sortable>;

/** The column a table is sorted by. `null` is the order the rows arrived in. */
export class Sorting<K extends string = string> {
  private readonly current = signal<Order<K> | null>(null);
  readonly order = this.current.asReadonly();

  /** First click sorts, second turns it around, third goes back to the original order. */
  toggle(key: K, startsDescending: boolean): void {
    this.current.update((order) => {
      if (order?.key !== key) return { key, descending: startsDescending };
      return order.descending === startsDescending ? { key, descending: !startsDescending } : null;
    });
  }
}

/** Rows without the value go last, whichever way the table is sorted. */
export function sortRows<T, K extends string>(
  rows: readonly T[],
  columns: Columns<T, K>,
  order: Order<K> | null,
): T[] {
  if (!order) return [...rows];
  const read = columns[order.key];
  const direction = order.descending ? -1 : 1;
  const isMissing = (value: Sortable) => value === null || value === undefined || value === '';
  return [...rows].sort((left, right) => {
    const [a, b] = [read(left), read(right)];
    if (isMissing(a) || isMissing(b)) return Number(isMissing(a)) - Number(isMissing(b));
    return typeof a === 'string' && typeof b === 'string'
      ? a.localeCompare(b, 'en', { sensitivity: 'base', numeric: true }) * direction
      : (Number(a) - Number(b)) * direction;
  });
}

/** For times, so the newest counts as the highest. */
export const moment = (iso: string | null | undefined): number | null =>
  iso ? Date.parse(iso) : null;
