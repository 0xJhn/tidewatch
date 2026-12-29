import { Directive, ElementRef, afterRenderEffect, inject, input } from '@angular/core';
import { prefersReducedMotion } from './reduced-motion';

/** Children with `data-key` glide to their new place when the order of `keys` changes. */
@Directive({ selector: '[twGlide]' })
export class Glide {
  readonly keys = input.required<string>({ alias: 'twGlide' });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private tops = new Map<string, number>();

  constructor() {
    afterRenderEffect(() => {
      this.keys();
      const still = prefersReducedMotion();
      const tops = new Map<string, number>();
      for (const row of this.host.querySelectorAll<HTMLElement>(':scope > [data-key]')) {
        const key = row.dataset['key'] ?? '';
        tops.set(key, row.offsetTop);
        const moved = (this.tops.get(key) ?? row.offsetTop) - row.offsetTop;
        if (moved && !still && row.animate) {
          row.animate([{ transform: `translateY(${moved}px)` }, { transform: 'none' }], {
            duration: 620,
            easing: 'cubic-bezier(0.22, 0.8, 0.24, 1)',
          });
        }
      }
      this.tops = tops;
    });
  }
}
