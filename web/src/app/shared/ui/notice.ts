import { Component, computed, input, output } from '@angular/core';
import { describe } from '../format/problem';
import { Logo } from './logo';

/** One place for "loading", "nothing here" and "that failed", so every view says it the same way. */
@Component({
  selector: 'tw-notice',
  host: { '[attr.role]': 'failure() ? "alert" : "status"', '[class.slim]': 'slim()' },
  imports: [Logo],
  template: `
    @if (!slim() && !loading()) {
      <tw-logo [lookingBack]="!!failure()" />
    }
    @if (failure()) {
      <strong>{{ problem().title }}</strong>
      <p>{{ problem().detail }}</p>
      <button type="button" class="btn" (click)="retry.emit()">Try again</button>
    } @else if (loading()) {
      <svg viewBox="0 0 64 12" aria-hidden="true">
        <path d="M-16 6q4-6 8 0t8 0 8 0 8 0 8 0 8 0 8 0 8 0 8 0 8 0 8 0" />
      </svg>
      <p>{{ loading() }}</p>
    } @else {
      <strong>{{ title() }}</strong>
      <p><ng-content /></p>
    }
  `,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      align-content: center;
      gap: var(--gap-2);
      min-height: 180px;
      padding: var(--gap-5) var(--edge);
    }
    :host(.slim) {
      min-height: 0;
      padding-block: var(--gap-3);
    }
    tw-logo {
      margin-bottom: var(--gap-1);
      color: var(--line-strong);
      font-size: 56px;
    }
    strong {
      font-size: var(--text-lg);
      font-weight: 600;
    }
    p {
      max-width: 60ch;
      color: var(--ink-2);
    }
    svg {
      width: 64px;
      height: 12px;
      fill: none;
      stroke: var(--signal);
      stroke-width: 2;
    }
    path {
      animation: roll 900ms linear infinite;
    }
    @keyframes roll {
      to {
        transform: translateX(16px);
      }
    }
  `,
})
export class Notice {
  readonly title = input('');
  readonly loading = input('');
  readonly failure = input<unknown>(null);
  readonly slim = input(false);
  readonly retry = output<void>();
  protected readonly problem = computed(() => describe(this.failure()));
}
