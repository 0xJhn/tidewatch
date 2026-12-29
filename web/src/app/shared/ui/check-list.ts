import { Component, input } from '@angular/core';
import { Check, CheckLevel } from '../../core/models';

const LEVELS: Record<CheckLevel, { glyph: string; word: string }> = {
  Pass: { glyph: '✓', word: 'Good' },
  Warn: { glyph: '!', word: 'Careful' },
  Fail: { glyph: '✕', word: 'Bad' },
};

/** Every check with its outcome, worst first. */
@Component({
  selector: 'tw-check-list',
  template: `
    <ul>
      @for (check of checks(); track check.code) {
        <li [class]="check.level">
          <i aria-hidden="true">{{ levels[check.level].glyph }}</i>
          <span class="visually-hidden">{{ levels[check.level].word }}: </span>
          <strong>{{ check.label }}</strong>
          <span class="muted">{{ check.detail }}</span>
        </li>
      }
    </ul>
  `,
  styles: `
    ul {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
      gap: var(--gap-3);
    }
    li {
      display: grid;
      grid-template-columns: 18px 1fr;
      align-content: start;
    }
    i {
      font-style: normal;
      font-weight: 700;
    }
    .muted {
      grid-column: 2;
      overflow-wrap: anywhere;
    }
    .Pass i {
      color: var(--up);
    }
    .Warn i {
      color: var(--warn);
    }
    .Fail i {
      color: var(--down);
    }
  `,
})
export class CheckList {
  readonly checks = input.required<Check[]>();
  protected readonly levels = LEVELS;
}
