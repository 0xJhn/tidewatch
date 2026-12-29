import { Component, booleanAttribute, computed, input } from '@angular/core';
import { Tip } from '../ui/tip';
import { Sorting } from './sorting';

const ARROWS = { descending: '▼', ascending: '▲' };

/** `<th twSort="price" [sorting]="sorting">Price</th>`: a column title that sorts when clicked. */
@Component({
  selector: 'th[twSort]',
  imports: [Tip],
  host: { scope: 'col', '[attr.aria-sort]': 'direction()' },
  template: `
    <button type="button" [twTip]="tip()" (click)="sorting().toggle(key(), !isText())">
      <ng-content /><i aria-hidden="true">{{ arrow() }}</i>
    </button>
    <ng-content select="[beside]" />
  `,
  styles: `
    button {
      position: relative;
      padding: 4px 0;
      border: 0;
      background: none;
      color: inherit;
      font: inherit;
      cursor: pointer;
    }
    button:hover {
      color: var(--ink);
    }
    :host([aria-sort]) button {
      color: var(--signal);
    }
    /* Outside the flow, so titles stay lined up with their columns. */
    i {
      position: absolute;
      left: 100%;
      margin-left: 2px;
      opacity: 0;
      font-size: 8px;
      font-style: normal;
      line-height: 16px;
    }
    button:hover i {
      opacity: 0.5;
    }
    :host([aria-sort]) i {
      opacity: 1;
    }
    :host(.r) i {
      right: 100%;
      left: auto;
      margin: 0 2px 0 0;
    }
  `,
})
export class SortHeader {
  readonly key = input.required<string>({ alias: 'twSort' });
  readonly sorting = input.required<Sorting>();
  readonly tip = input('');
  /** Words start at A, numbers start at the highest. */
  readonly isText = input(false, { alias: 'text', transform: booleanAttribute });

  protected readonly direction = computed(() => {
    const order = this.sorting().order();
    if (order?.key !== this.key()) return null;
    return order.descending ? 'descending' : 'ascending';
  });
  /** Unsorted columns hint at what a click would do. */
  protected readonly arrow = computed(
    () => ARROWS[this.direction() ?? (this.isText() ? 'ascending' : 'descending')],
  );
}
