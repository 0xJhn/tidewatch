import { Component, computed, input } from '@angular/core';
import { FeedRun } from '../../core/models';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';

const COLUMNS = {
  name: (feed) => feed.name,
  state: (feed) => (feed.lastError ? 0 : feed.lastRunAt ? 2 : 1),
  lastRun: (feed) => moment(feed.lastRunAt),
  found: (feed) => feed.lastFound,
  error: (feed) => feed.lastError,
} satisfies Columns<FeedRun>;

/** How the last run of each feed went. */
@Component({
  selector: 'tw-feed-table',
  imports: [AgoPipe, SortHeader],
  template: `
    <div class="table-scroll">
      <table class="table">
        <thead>
          <tr>
            <th twSort="name" [sorting]="sorting" text>Source</th>
            <th twSort="state" [sorting]="sorting" text>State</th>
            <th twSort="lastRun" [sorting]="sorting">Last run</th>
            <th class="r" twSort="found" [sorting]="sorting">Found</th>
            <th class="fill" twSort="error" [sorting]="sorting" text>Last error</th>
          </tr>
        </thead>
        <tbody>
          @for (feed of rows(); track feed.name) {
            <tr>
              <td>
                <strong>{{ feed.name }}</strong>
              </td>
              @if (feed.lastError) {
                <td class="warning"><span aria-hidden="true">▲</span> Has an error</td>
              } @else if (feed.lastRunAt) {
                <td class="ok"><span aria-hidden="true">●</span> Working</td>
              } @else {
                <td class="muted">Not run yet</td>
              }
              <td class="muted">{{ feed.lastRunAt | ago }}</td>
              <td class="r num">{{ feed.lastFound }}</td>
              <td class="fill" [title]="feed.lastError ?? ''">{{ feed.lastError ?? 'None' }}</td>
            </tr>
          } @empty {
            <tr>
              <td colspan="5" class="muted">Nothing has run yet.</td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styleUrl: './system-page.scss',
})
export class FeedTable {
  readonly feeds = input.required<FeedRun[]>();
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly rows = computed(() => sortRows(this.feeds(), COLUMNS, this.sorting.order()));
}
