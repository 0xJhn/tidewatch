import { Component, inject, input } from '@angular/core';
import { Panels } from '../../core/panels';
import { Avatar } from './avatar';

/** A coin's picture and symbol. Opens the coin's sheet. */
@Component({
  selector: 'tw-coin-name',
  imports: [Avatar],
  template: `
    <tw-avatar [url]="logoUrl()" [symbol]="symbol()" />
    <button type="button" class="link-btn" (click)="open($event)">{{ symbol() }}</button>
    @if (note()) {
      <span class="muted" [title]="note()">{{ note() }}</span>
    }
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--gap-2);
      min-width: 0;
    }
    button {
      overflow: hidden;
      flex: none;
      max-width: 14ch;
      font-weight: 600;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    span {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
})
export class CoinName {
  readonly address = input.required<string>();
  readonly symbol = input.required<string>();
  readonly logoUrl = input<string | null>(null);
  readonly note = input('');
  private readonly panels = inject(Panels);

  protected open(event: Event): void {
    event.stopPropagation();
    this.panels.openCoin(this.address());
  }
}
