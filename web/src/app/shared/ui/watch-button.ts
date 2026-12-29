import { Component, computed, inject, input } from '@angular/core';
import { Coin } from '../../core/models';
import { WatchStore } from '../../core/watch/watch-store';

/** A star that puts a coin on your watchlist or takes it off. */
@Component({
  selector: 'tw-watch-button',
  template: `
    <button
      type="button"
      [attr.aria-pressed]="isWatched()"
      [attr.aria-label]="'Watch ' + coin().symbol"
      [disabled]="!isWatched() && store.isFull()"
      [title]="
        isWatched() ? 'On your watchlist' : store.isFull() ? 'Your watchlist is full' : 'Watch'
      "
      (click)="toggle($event)"
    >
      {{ isWatched() ? '★' : '☆' }}
    </button>
  `,
  styles: `
    button {
      min-width: 24px;
      min-height: 24px;
      padding: 0;
      border: 0;
      background: none;
      color: var(--ink-3);
      font-size: 15px;
      line-height: 1;
      cursor: pointer;
    }
    button:hover:not(:disabled),
    button[aria-pressed='true'] {
      color: var(--signal);
    }
    button:disabled {
      opacity: 0.4;
      cursor: not-allowed;
    }
  `,
})
export class WatchButton {
  readonly coin = input.required<Pick<Coin, 'address' | 'symbol' | 'priceUsd'>>();
  protected readonly store = inject(WatchStore);
  protected readonly isWatched = computed(() => this.store.has(this.coin().address));

  protected toggle(event: Event): void {
    event.stopPropagation();
    if (this.isWatched()) this.store.remove(this.coin().address);
    else this.store.add(this.coin());
  }
}
