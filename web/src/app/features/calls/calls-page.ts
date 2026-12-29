import { Component, computed, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { CallTable } from './call-table';
import { SignalTable } from './signal-table';

@Component({
  selector: 'tw-calls-page',
  imports: [CallTable, SignalTable],
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <h1>Calls</h1>
          <p>
            @if (showsSignals()) {
              Moments GMGN flagged: big buys, jumps, takeovers and creators taking out their fees.
            } @else {
              Coins people recommend on GMGN, how that went, and whether the caller sold. Posts are
              written by strangers who may own the coin.
            }
          </p>
        </div>
        <div class="segments" role="group" aria-label="What to show">
          <button type="button" [attr.aria-pressed]="!showsSignals()" (click)="choose(null)">
            Public calls
          </button>
          <button type="button" [attr.aria-pressed]="showsSignals()" (click)="choose('signals')">
            Market signals
          </button>
        </div>
      </div>
      @if (showsSignals()) {
        <tw-signal-table />
      } @else {
        <tw-call-table />
      }
    </div>
  `,
})
export class CallsPage {
  /** `?show=signals` opens the other list. */
  readonly show = input<string>();
  private readonly router = inject(Router);
  protected readonly showsSignals = computed(() => this.show() === 'signals');

  protected choose(show: string | null): void {
    void this.router.navigate([], { queryParams: { show }, queryParamsHandling: 'merge' });
  }
}
