import { Component, computed, input } from '@angular/core';
import { Stage } from '../../core/models';
import { STAGES } from '../format/stage';
import { Tip } from './tip';

@Component({
  selector: 'tw-stage',
  imports: [Tip],
  template: `
    <span
      class="badge"
      [style.--tone]="'var(--stage-' + info().tone + ')'"
      [twTip]="info().meaning"
    >
      <svg viewBox="0 0 16 12" aria-hidden="true"><path [attr.d]="info().glyph" /></svg>
      {{ info().label }}
    </span>
  `,
  styles: `
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 7px;
      color: var(--tone);
      font-size: var(--text-md);
      font-weight: 600;
      white-space: nowrap;
      cursor: help;
    }
    svg {
      flex: none;
      width: 18px;
      height: 14px;
      fill: none;
      stroke: currentColor;
      stroke-width: 1.9;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
})
export class StageBadge {
  readonly stage = input.required<Stage>();
  protected readonly info = computed(() => STAGES[this.stage()]);
}
