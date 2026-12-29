import { Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { ThemesApi } from '../../core/api/themes-api';
import { Theme, ThemeDraft } from '../../core/models';
import { describe } from '../../shared/format/problem';
import { UNSORTED, addKeywords, toDraft, toSlug, whatIsMissing } from './theme-form';

/** Creates a theme when `theme` is null, otherwise changes or deletes it. */
@Component({
  selector: 'tw-theme-editor',
  templateUrl: './theme-editor.html',
  styleUrl: './theme-editor.scss',
})
export class ThemeEditor {
  readonly theme = input.required<Theme | null>();
  /** The slug to show next, or null after a delete. */
  readonly saved = output<string | null>();
  private readonly api = inject(ThemesApi);

  protected readonly draft = linkedSignal(() => toDraft(this.theme()));
  protected readonly typed = linkedSignal({ source: this.theme, computation: () => '' });
  protected readonly isConfirming = linkedSignal({ source: this.theme, computation: () => false });
  protected readonly message = linkedSignal({ source: this.theme, computation: () => '' });
  protected readonly isBusy = signal(false);
  protected readonly isUnsorted = computed(() => this.theme()?.slug === UNSORTED);

  protected change(part: Partial<ThemeDraft>): void {
    this.draft.update((draft) => ({ ...draft, ...part }));
  }

  protected addTyped(event?: Event): void {
    event?.preventDefault();
    this.change({ keywords: addKeywords(this.draft().keywords, this.typed()) });
    this.typed.set('');
  }

  protected removeKeyword(word: string): void {
    this.change({ keywords: this.draft().keywords.filter((keyword) => keyword !== word) });
  }

  protected save(event: Event): void {
    event.preventDefault();
    this.addTyped();
    const draft = this.draft();
    const missing = whatIsMissing(draft);
    if (missing) {
      this.message.set(missing);
      return;
    }
    const slug = this.theme()?.slug;
    if (slug) this.run(this.api.update(slug, draft), slug);
    else this.run(this.api.create(toSlug(draft.name), draft), toSlug(draft.name));
  }

  protected remove(): void {
    const slug = this.theme()?.slug;
    if (slug) this.run(this.api.remove(slug), null);
  }

  private run(request: Observable<unknown>, next: string | null): void {
    this.isBusy.set(true);
    this.message.set('');
    request.subscribe({
      next: () => {
        this.isBusy.set(false);
        this.saved.emit(next);
      },
      error: (error: unknown) => {
        this.isBusy.set(false);
        const problem = describe(error);
        this.message.set(`${problem.title}. ${problem.detail}`);
      },
    });
  }
}
