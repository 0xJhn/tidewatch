import { Component, computed, input } from '@angular/core';
import { Suspicion as Level, TrustFlag } from '../../core/models';
import { Tip } from './tip';

const LEVELS: Record<Level, { label: string; meaning: string; bars: number }> = {
  Low: { label: 'Low', meaning: 'Nothing odd found. All volume counts.', bars: 1 },
  Medium: { label: 'Medium', meaning: 'Some things look off. Half the volume counts.', bars: 2 },
  High: { label: 'High', meaning: 'Volume looks faked. None of it counts.', bars: 3 },
};

/** Suspicion level as word and bars, with the reasons in the tooltip. */
@Component({
  selector: 'tw-suspicion',
  imports: [Tip],
  template: `
    <span class="level" [class]="level()" tabindex="0" [twTip]="tip()">
      <span class="bars" aria-hidden="true">
        @for (bar of [1, 2, 3]; track bar) {
          <i [class.on]="bar <= info().bars"></i>
        }
      </span>
      <span class="visually-hidden">Suspicion</span>
      {{ info().label }}
    </span>
  `,
  styles: `
    .level {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      color: var(--ink-2);
      cursor: help;
    }
    .Medium {
      color: var(--warn);
    }
    .High {
      color: var(--down);
      font-weight: 600;
    }
    .bars {
      display: flex;
      gap: 2px;
    }
    i {
      width: 3px;
      height: 11px;
      border-radius: 1px;
      background: var(--line-strong);
    }
    .on {
      background: currentColor;
    }
  `,
})
export class Suspicion {
  readonly level = input.required<Level>();
  readonly flags = input<TrustFlag[]>([]);
  protected readonly info = computed(() => LEVELS[this.level()]);
  protected readonly tip = computed(() =>
    [this.info().meaning, ...this.flags().map((flag) => `${flag.label}: ${flag.detail}`)].join(' '),
  );
}
