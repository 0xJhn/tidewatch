import { Component, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { clockTime } from '../format/format';
import { latestValue } from '../latest-value';
import { Notice } from './notice';

/** Explains why a list with GMGN data is empty: no key yet, a pause, or simply nothing there. */
@Component({
  selector: 'tw-flow-notice',
  imports: [Notice, RouterLink],
  template: `
    @if (status()?.source; as source) {
      @if (!source.hasKey) {
        <tw-notice [slim]="slim()" title="GMGN is not connected yet">
          This page needs your free GMGN key.
          <a class="out-link" routerLink="/system">See how to connect it</a>
        </tw-notice>
      } @else if (source.pausedUntil && isLater(source.pausedUntil)) {
        <tw-notice [slim]="slim()" title="GMGN asked for a pause">
          Too many requests. TideWatch goes on at {{ clockTime(source.pausedUntil) }}.
        </tw-notice>
      } @else if (source.message) {
        <tw-notice [slim]="slim()" title="GMGN doesn't answer">{{ source.message }}</tw-notice>
      } @else {
        <tw-notice [slim]="slim()" [title]="title()"><ng-content /></tw-notice>
      }
    } @else {
      <tw-notice [slim]="slim()" [title]="title()" />
    }
  `,
})
export class FlowNotice {
  readonly title = input.required<string>();
  readonly slim = input(false);
  private readonly api = inject(FlowApi);
  private readonly clock = inject(Clock);
  private readonly tick = this.clock.every(15);
  protected readonly clockTime = clockTime;
  protected readonly status = latestValue(
    rxResource({ params: () => ({ tick: this.tick() }), stream: () => this.api.status() }),
    () => 'status',
  );
  protected readonly isLater = (iso: string) => Date.parse(iso) > this.clock.now();
}
