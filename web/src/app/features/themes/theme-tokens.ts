import { Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ThemesApi } from '../../core/api/themes-api';
import { Assignment, AssignmentMethod, Theme } from '../../core/models';
import { describe } from '../../shared/format/problem';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { Notice } from '../../shared/ui/notice';
import { Pager } from '../../shared/ui/pager';

/** The most the API gives at once, so sorting covers as much as possible. */
const TAKE = 200;

const METHODS: Record<AssignmentMethod, string> = {
  SourceHint: 'Tagged by its source',
  Keyword: 'Keyword',
  Copilot: 'Copilot',
  Manual: 'Moved by you',
};

const COLUMNS = {
  name: (item) => item.symbol,
  method: (item) => METHODS[item.method],
} satisfies Columns<Assignment>;

/** The tokens in a theme, how each got there, and a way to put a wrong one right. */
@Component({
  selector: 'tw-theme-tokens',
  imports: [Notice, Pager, RouterLink, SortHeader],
  template: `
    @if (resource.error() && !page()) {
      <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
    } @else if (!page()) {
      <tw-notice [slim]="true" loading="Fetching tokens" />
    } @else if (!page()?.items?.length) {
      <tw-notice [slim]="true" title="No tokens in this theme"
        >Add keywords, or move a token here.</tw-notice
      >
    } @else {
      @if (problem()) {
        <p class="problem" role="alert">{{ problem() }}</p>
      }
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="name" [sorting]="sorting" text>Token</th>
              <th twSort="method" [sorting]="sorting" text>Put here by</th>
              <th scope="col">Move to</th>
            </tr>
          </thead>
          <tbody>
            @for (item of rows(); track item.tokenAddress) {
              <tr>
                <td class="fill">
                  <a routerLink="/tokens" [queryParams]="{ token: item.tokenAddress }">{{
                    item.symbol || item.tokenAddress
                  }}</a>
                  <span class="muted"> {{ item.name }}</span>
                </td>
                <td class="muted">{{ methods[item.method] }}</td>
                <td>
                  <select
                    class="input"
                    [attr.aria-label]="'Move ' + item.symbol + ' to another theme'"
                    [disabled]="moving() !== null"
                    (change)="move(item.tokenAddress, $any($event.target).value)"
                  >
                    @for (theme of themes(); track theme.slug) {
                      <option [value]="theme.slug" [selected]="theme.slug === item.themeSlug">
                        {{ theme.name }}
                      </option>
                    }
                  </select>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
      <tw-pager
        [skip]="skip()"
        [take]="take"
        [total]="page()?.total ?? 0"
        (moved)="skip.set($event)"
      />
    }
  `,
  styles: `
    a {
      font-weight: 600;
      text-decoration: none;
    }
    a:hover {
      color: var(--signal);
    }
    .table td {
      height: 38px;
    }
    select {
      min-height: 28px;
      width: 150px;
      padding-block: 2px;
    }
    .problem {
      padding: var(--gap-2) var(--edge);
      color: var(--down);
    }
  `,
})
export class ThemeTokens {
  readonly slug = input.required<string>();
  readonly themes = input.required<Theme[]>();
  readonly moved = output<void>();
  private readonly api = inject(ThemesApi);

  protected readonly take = TAKE;
  protected readonly methods = METHODS;
  protected readonly skip = linkedSignal({ source: this.slug, computation: () => 0 });
  protected readonly moving = signal<string | null>(null);
  protected readonly problem = linkedSignal({ source: this.slug, computation: () => '' });
  protected readonly resource = rxResource({
    params: () => ({ slug: this.slug(), skip: this.skip() }),
    stream: ({ params }) => this.api.tokens(params.slug, params.skip, TAKE),
  });
  protected readonly page = latestValue(this.resource, () => `${this.slug()}|${this.skip()}`);

  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly rows = computed(() =>
    sortRows(this.page()?.items ?? [], COLUMNS, this.sorting.order()),
  );

  protected move(address: string, themeSlug: string): void {
    this.moving.set(address);
    this.problem.set('');
    this.api.assign(address, themeSlug).subscribe({
      next: () => {
        this.moving.set(null);
        this.resource.reload();
        this.moved.emit();
      },
      error: (error: unknown) => {
        this.moving.set(null);
        this.problem.set(describe(error).title);
      },
    });
  }
}
