import { Component, DestroyRef, computed, effect, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { Panels } from '../../core/panels';
import { RadarStore } from '../../core/radar/radar-store';
import { Notice } from '../../shared/ui/notice';
import { StatusStrip } from './status-strip';
import { ThemeDetailPanel } from './theme-detail-panel';
import { ThemeTable } from './theme-table';
import { Tide } from './tide';

@Component({
  selector: 'tw-radar-page',
  imports: [Notice, StatusStrip, ThemeDetailPanel, ThemeTable, Tide],
  templateUrl: './radar-page.html',
  styleUrl: './radar-page.scss',
  host: { '(document:keydown.escape)': 'leaveTheme()' },
})
export class RadarPage {
  /** Selected theme, from `?theme=` so a view can be bookmarked. */
  readonly theme = input<string>();
  protected readonly store = inject(RadarStore);
  protected readonly themes = computed(() => this.store.view()?.themes ?? []);
  private readonly router = inject(Router);
  private readonly panels = inject(Panels);

  constructor() {
    const root = document.documentElement;
    effect(() => root.toggleAttribute('data-rewound', this.store.isRewound()));
    inject(DestroyRef).onDestroy(() => {
      root.removeAttribute('data-rewound');
      this.store.backToLive();
    });
  }

  /** Escape closes one thing at a time, and an open sheet lies on top. */
  protected leaveTheme(): void {
    if (!this.panels.isOpen()) this.select(null);
  }

  protected select(slug: string | null): void {
    const theme = slug === this.theme() ? null : slug;
    void this.router.navigate([], { queryParams: { theme }, queryParamsHandling: 'merge' });
  }
}
