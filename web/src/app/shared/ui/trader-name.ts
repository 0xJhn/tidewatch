import { Component, computed, inject, input } from '@angular/core';
import { TraderTag } from '../../core/models';
import { Panels } from '../../core/panels';
import { shortAddress } from '../format/format';
import { Avatar } from './avatar';

/** A watched wallet by name if it has one. Opens the trader's sheet. */
@Component({
  selector: 'tw-trader-name',
  imports: [Avatar],
  template: `
    <tw-avatar [url]="trader().avatarUrl ?? null" [symbol]="name()" />
    <button type="button" class="link-btn" (click)="open($event)">{{ name() }}</button>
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
      font-weight: 600;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
})
export class TraderName {
  readonly trader = input.required<Pick<TraderTag, 'wallet' | 'name'> & Partial<TraderTag>>();
  private readonly panels = inject(Panels);
  protected readonly name = computed(
    () => this.trader().name ?? shortAddress(this.trader().wallet),
  );

  protected open(event: Event): void {
    event.stopPropagation();
    this.panels.openTrader(this.trader().wallet);
  }
}
