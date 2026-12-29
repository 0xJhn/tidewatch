import { Component, computed, input, linkedSignal } from '@angular/core';
import { webUrl } from '../format/safe-url';

@Component({
  selector: 'tw-avatar',
  template: `
    @if (source(); as src) {
      <img
        [src]="src"
        alt=""
        width="24"
        height="24"
        loading="lazy"
        decoding="async"
        referrerpolicy="no-referrer"
        (error)="failed.set(true)"
      />
    } @else {
      <span aria-hidden="true">{{ initial() }}</span>
    }
  `,
  styles: `
    :host {
      display: block;
      flex: none;
      width: 24px;
      height: 24px;
    }
    img,
    span {
      display: grid;
      place-items: center;
      width: 100%;
      height: 100%;
      border-radius: 50%;
      background: var(--reef);
      object-fit: cover;
    }
    span {
      color: var(--ink-2);
      font: 600 var(--text-xs) / 1 var(--font-body);
    }
  `,
})
export class Avatar {
  readonly url = input.required<string | null>();
  readonly symbol = input.required<string>();
  protected readonly failed = linkedSignal({ source: this.url, computation: () => false });
  protected readonly source = computed(() => (this.failed() ? null : webUrl(this.url())));
  protected readonly initial = computed(() => [...this.symbol().trim()][0]?.toUpperCase() ?? '?');
}
