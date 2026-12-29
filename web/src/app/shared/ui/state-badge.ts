import { Component, computed, input } from '@angular/core';
import { StateInfo } from '../format/flow-state';
import { Tip } from './tip';

/** A state as a sign, a word and an explanation. */
@Component({
  selector: 'tw-state',
  imports: [Tip],
  template: `
    <span tabindex="0" [style.color]="'var(--' + info().tone + ')'" [twTip]="tip()">
      <i aria-hidden="true">{{ info().glyph }}</i> {{ info().label }}
    </span>
  `,
  styles: `
    span {
      font-weight: 600;
      white-space: nowrap;
      cursor: help;
    }
    i {
      display: inline-block;
      width: 1.1em;
      font-style: normal;
      text-align: center;
    }
  `,
})
export class StateBadge {
  readonly info = input.required<StateInfo>();
  /** What made it so, shown after the general meaning. */
  readonly why = input('');
  protected readonly tip = computed(() => `${this.info().meaning} ${this.why()}`.trim());
}
