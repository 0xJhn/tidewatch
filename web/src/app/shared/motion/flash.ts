import { Directive, ElementRef, afterRenderEffect, inject, input } from '@angular/core';
import { prefersReducedMotion } from './reduced-motion';

/**
 * Lights up a number for a moment when it changes, like plankton when the water moves.
 * Only when the printed text changes: 1.71 to 1.72 still reads "1.7x", so that stays dark.
 */
@Directive({ selector: '[twFlash]' })
export class Flash {
  readonly value = input.required<number | null>({ alias: 'twFlash' });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private before: { value: number; text: string } | null = null;

  constructor() {
    afterRenderEffect(() => {
      const value = this.value();
      const before = this.before;
      const text = this.host.textContent;
      this.before = value === null ? null : { value, text };
      if (value === null || !before || before.text === text) return;
      if (!this.host.animate || prefersReducedMotion()) return;
      const tone = value > before.value ? 'up' : 'down';
      this.host.animate([{ backgroundColor: `var(--${tone}-wash)`, color: `var(--${tone})` }, {}], {
        duration: 1100,
        easing: 'ease-out',
      });
    });
  }
}
