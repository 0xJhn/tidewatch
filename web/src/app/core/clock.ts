import { DestroyRef, Injectable, Signal, computed, inject, signal } from '@angular/core';

/** The current time as a signal, so "12 s ago" keeps counting without change detection tricks. */
@Injectable({ providedIn: 'root' })
export class Clock {
  private readonly current = signal(Date.now());
  readonly now = this.current.asReadonly();

  constructor() {
    const timer = setInterval(() => this.current.set(Date.now()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /** A number that goes up every so many seconds. In a resource's params it means "ask again". */
  every(seconds: number): Signal<number> {
    return computed(() => Math.floor(this.now() / (seconds * 1000)));
  }
}
