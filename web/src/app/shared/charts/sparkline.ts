import { Component, computed, input } from '@angular/core';
import { measuredWidth } from '../motion/measured-width';
import { linePath, linear } from './scale';

const HEIGHT = 26;

/** A small trend line that fills its cell. */
@Component({
  selector: 'tw-sparkline',
  template: `
    <svg [attr.width]="width()" height="26" aria-hidden="true">
      <path [attr.d]="path()" />
      @if (end(); as dot) {
        <circle [attr.cx]="dot.x" [attr.cy]="dot.y" r="2.5" />
      }
    </svg>
  `,
  styles: `
    :host {
      position: relative;
      display: block;
      height: 26px;
      overflow: hidden;
    }
    /* Out of the flow, or its width would hold the column open. */
    svg {
      position: absolute;
    }
    path {
      fill: none;
      stroke: var(--foam);
      stroke-width: 1.5;
      stroke-linejoin: round;
    }
    circle {
      fill: var(--signal);
    }
  `,
})
export class Sparkline {
  readonly values = input.required<number[]>();
  protected readonly width = measuredWidth(96);
  private readonly dots = computed(() => {
    const values = this.values();
    if (values.length < 2) return [];
    const x = linear([0, values.length - 1], [2, this.width() - 4]);
    const y = linear([0, Math.max(...values, 1)], [HEIGHT - 2, 4]);
    return values.map((value, i) => ({ x: x(i), y: y(value) }));
  });
  protected readonly path = computed(() => linePath(this.dots()));
  protected readonly end = computed(() => this.dots().at(-1));
}
