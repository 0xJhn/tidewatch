import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ThemesApi } from '../../core/api/themes-api';
import { latestValue } from '../../shared/latest-value';
import { Notice } from '../../shared/ui/notice';
import { Suggestions } from './suggestions';
import { ThemeEditor } from './theme-editor';
import { ThemeTokens } from './theme-tokens';

const NEW = 'new';

@Component({
  selector: 'tw-themes-page',
  imports: [Notice, Suggestions, ThemeEditor, ThemeTokens],
  templateUrl: './themes-page.html',
  styleUrl: './themes-page.scss',
})
export class ThemesPage {
  /** Slug being edited, or "new", from `?edit=`. */
  readonly edit = input<string>();
  private readonly api = inject(ThemesApi);
  private readonly router = inject(Router);

  protected readonly themesResource = rxResource({ stream: () => this.api.list() });
  protected readonly suggestionsResource = rxResource({ stream: () => this.api.suggestions() });
  protected readonly statusResource = rxResource({ stream: () => this.api.status() });
  protected readonly themes = latestValue(this.themesResource, () => 'themes');
  protected readonly suggestions = latestValue(this.suggestionsResource, () => 'suggestions');
  protected readonly status = latestValue(this.statusResource, () => 'status');

  protected readonly isNew = computed(() => this.edit() === NEW);
  protected readonly chosen = computed(() => {
    const themes = this.themes() ?? [];
    return this.isNew() ? null : (themes.find((t) => t.slug === this.edit()) ?? themes[0] ?? null);
  });

  protected choose(slug: string | null): void {
    void this.router.navigate([], { queryParams: { edit: slug } });
  }

  protected afterSave(slug: string | null): void {
    this.refresh();
    this.choose(slug);
  }

  protected refresh(): void {
    this.themesResource.reload();
    this.suggestionsResource.reload();
    this.statusResource.reload();
  }
}
