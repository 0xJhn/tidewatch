import { Resource, Signal, linkedSignal } from '@angular/core';

/** A resource's value that stays on screen while the same thing reloads, and clears when `key` changes. */
export function latestValue<T>(
  resource: Resource<T | undefined>,
  key: () => unknown,
): Signal<T | undefined> {
  return linkedSignal<{ value: T | undefined; key: unknown }, T | undefined>({
    source: () => ({ value: resource.hasValue() ? resource.value() : undefined, key: key() }),
    computation: (now, before) =>
      now.value ?? (before && before.source.key === now.key ? before.value : undefined),
  }).asReadonly();
}
