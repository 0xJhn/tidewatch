import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Assignment, Page, Theme, ThemeDraft, ThemeSuggestion, ThemesStatus } from '../models';

@Injectable({ providedIn: 'root' })
export class ThemesApi {
  private readonly http = inject(HttpClient);

  list() {
    return this.http.get<Theme[]>('/api/themes');
  }

  create(slug: string, draft: ThemeDraft) {
    return this.http.post<Theme>('/api/themes', { slug, ...draft });
  }

  update(slug: string, draft: ThemeDraft) {
    return this.http.put<Theme>(`/api/themes/${encodeURIComponent(slug)}`, draft);
  }

  remove(slug: string) {
    return this.http.delete<void>(`/api/themes/${encodeURIComponent(slug)}`);
  }

  tokens(slug: string, skip: number, take: number) {
    return this.http.get<Page<Assignment>>(`/api/themes/${encodeURIComponent(slug)}/tokens`, {
      params: { skip, take },
    });
  }

  assign(address: string, themeSlug: string) {
    return this.http.put<Assignment>(`/api/assignments/${encodeURIComponent(address)}`, {
      themeSlug,
    });
  }

  suggestions() {
    return this.http.get<ThemeSuggestion[]>('/api/theme-suggestions');
  }

  accept(word: string, name: string, icon: string) {
    return this.http.post<Theme>(`/api/theme-suggestions/${encodeURIComponent(word)}/accept`, {
      name,
      icon,
    });
  }

  status() {
    return this.http.get<ThemesStatus>('/api/themes/status');
  }
}
