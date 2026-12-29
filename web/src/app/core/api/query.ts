type QueryValue = string | number | null | undefined;

/** Drops empty values so optional filters never reach the URL. */
export function query(values: Record<string, QueryValue>): Record<string, string | number> {
  return Object.fromEntries(
    Object.entries(values).filter(
      (entry): entry is [string, string | number] =>
        entry[1] !== null && entry[1] !== undefined && entry[1] !== '',
    ),
  );
}
