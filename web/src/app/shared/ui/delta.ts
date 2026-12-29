import { Component, computed, input } from '@angular/core';
import { change } from '../format/format';

/** A signed percentage. The sign carries the direction, colour only helps. */
@Component({
  selector: 'tw-delta',
  template: `<span class="num" [class]="direction()">{{ text() }}</span>`,
  styles: `
    .up {
      color: var(--up);
    }
    .down {
      color: var(--down);
    }
    .flat {
      color: var(--ink-3);
    }
  `,
})
export class Delta {
  readonly value = input.required<number | null>();
  protected readonly text = computed(() => change(this.value()));
  protected readonly direction = computed(() =>
    this.text().startsWith('+') ? 'up' : this.text().startsWith('-') ? 'down' : 'flat',
  );
}
