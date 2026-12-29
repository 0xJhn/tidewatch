import { DestroyRef, Directive, ElementRef, inject, input } from '@angular/core';

const GAP = 8;
let nextId = 0;

/** Plain text shown on hover and keyboard focus. */
@Directive({
  selector: '[twTip]',
  host: {
    '(pointerenter)': 'show()',
    '(pointerleave)': 'hide()',
    '(focus)': 'show()',
    '(blur)': 'hide()',
    '(keydown.escape)': 'hide()',
  },
})
export class Tip {
  readonly text = input.required<string>({ alias: 'twTip' });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private bubble?: HTMLElement;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.hide());
  }

  protected show(): void {
    if (this.bubble || !this.text()) return;
    const bubble = document.createElement('div');
    bubble.className = 'tip';
    bubble.id = `tip-${nextId++}`;
    bubble.role = 'tooltip';
    bubble.textContent = this.text();
    // Inside an open dialog the bubble must live there too, or it ends up behind it.
    (this.host.closest('dialog') ?? document.body).append(bubble);
    this.host.setAttribute('aria-describedby', bubble.id);
    this.bubble = bubble;
    this.place(bubble);
  }

  protected hide(): void {
    this.bubble?.remove();
    this.bubble = undefined;
    this.host.removeAttribute('aria-describedby');
  }

  private place(bubble: HTMLElement): void {
    const anchor = this.host.getBoundingClientRect();
    const { width, height } = bubble.getBoundingClientRect();
    const left = Math.min(Math.max(GAP, anchor.left), window.innerWidth - width - GAP);
    const below = anchor.bottom + GAP;
    const top = below + height > window.innerHeight ? anchor.top - height - GAP : below;
    bubble.style.translate = `${Math.round(left)}px ${Math.round(top)}px`;
  }
}
