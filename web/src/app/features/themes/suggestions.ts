import { Component, inject, input, output, signal } from '@angular/core';
import { ThemesApi } from '../../core/api/themes-api';
import { ThemeSuggestion } from '../../core/models';
import { describe } from '../../shared/format/problem';

const titleCase = (word: string) => word.charAt(0).toUpperCase() + word.slice(1);

@Component({
  selector: 'tw-suggestions',
  template: `
    <ul>
      @for (item of suggestions(); track item.word) {
        <li>
          <p>
            <strong>{{ item.word }}</strong>
            <span class="muted"
              ><span class="num">{{ item.tokenCount }}</span> unsorted tokens</span
            >
          </p>
          <p class="examples faint">{{ item.examples.join(', ') }}</p>
          @if (open() === item.word) {
            <form (submit)="$event.preventDefault(); accept(item.word, icon.value, name.value)">
              <input #icon class="input icon" maxlength="16" aria-label="Emoji" value="🌊" />
              <input
                #name
                class="input"
                maxlength="60"
                aria-label="Theme name"
                [value]="titleCase(item.word)"
              />
              <button type="submit" class="btn btn-main" [disabled]="isBusy()">Create theme</button>
            </form>
            @if (problem()) {
              <p role="alert" class="problem">{{ problem() }}</p>
            }
          } @else {
            <button type="button" class="btn" (click)="problem.set(''); open.set(item.word)">
              Make it a theme
            </button>
          }
        </li>
      } @empty {
        <li class="muted">
          Nothing stands out. Words that many unsorted tokens share show up here.
        </li>
      }
    </ul>
  `,
  styles: `
    li {
      display: grid;
      justify-items: start;
      gap: 4px;
      padding: var(--gap-3) var(--edge);
      border-bottom: 1px solid var(--line);
    }
    p {
      max-width: 100%;
    }
    strong {
      margin-right: var(--gap-2);
      font-size: var(--text-lg);
    }
    .examples {
      overflow: hidden;
      font-size: var(--text-sm);
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    form {
      display: flex;
      gap: var(--gap-2);
      width: 100%;
    }
    .icon {
      width: 48px;
      text-align: center;
    }
    .problem {
      color: var(--down);
    }
  `,
})
export class Suggestions {
  readonly suggestions = input.required<ThemeSuggestion[]>();
  readonly accepted = output<void>();
  private readonly api = inject(ThemesApi);

  protected readonly titleCase = titleCase;
  protected readonly open = signal<string | null>(null);
  protected readonly isBusy = signal(false);
  protected readonly problem = signal('');

  protected accept(word: string, icon: string, name: string): void {
    if (!icon.trim() || !name.trim()) {
      this.problem.set('A theme needs an emoji and a name.');
      return;
    }
    this.isBusy.set(true);
    this.api.accept(word, name.trim(), icon.trim()).subscribe({
      next: () => {
        this.isBusy.set(false);
        this.open.set(null);
        this.accepted.emit();
      },
      error: (error: unknown) => {
        this.isBusy.set(false);
        this.problem.set(describe(error).title);
      },
    });
  }
}
