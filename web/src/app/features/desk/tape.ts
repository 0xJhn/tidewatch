import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { WalletKind } from '../../core/models';
import { Panels } from '../../core/panels';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { TraderName } from '../../shared/ui/trader-name';

const TAKE = 60;

/** Every trade of the watched wallets as it comes in. */
@Component({
  selector: 'tw-tape',
  imports: [AgoPipe, FlowNotice, FormatPipe, Notice, TraderName],
  template: `
    <div class="head">
      <h2>Live trades</h2>
      <div class="segments" role="group" aria-label="Whose trades">
        @for (choice of choices; track choice.label) {
          <button
            type="button"
            [attr.aria-pressed]="kind() === choice.kind"
            (click)="kind.set(choice.kind)"
          >
            {{ choice.label }}
          </button>
        }
      </div>
    </div>
    @if (rows()?.length) {
      <ol>
        @for (row of rows(); track row.trade.id) {
          <li [class]="row.trade.side">
            <tw-trader-name [trader]="row.trader" />
            <span class="num amount">{{ row.trade.amountUsd | fmt: 'usd' }}</span>
            <span class="what">
              <b>{{ row.trade.side === 'Buy' ? 'Bought' : 'Sold' }}</b>
              <button
                type="button"
                class="link-btn"
                (click)="panels.openCoin(row.trade.coinAddress)"
              >
                {{ row.trade.symbol }}
              </button>
              <span class="faint">at {{ row.trade.marketCapUsd | fmt: 'usd' }} cap</span>
            </span>
            <span class="faint when">{{ row.trade.at | ago }}</span>
          </li>
        }
      </ol>
    } @else if (resource.error()) {
      <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
    } @else if (rows()) {
      <tw-flow-notice [slim]="true" title="No trades yet"
        >The first ones arrive within a minute.</tw-flow-notice
      >
    } @else {
      <tw-notice [slim]="true" loading="Listening" />
    }
  `,
  styles: `
    :host {
      display: block;
      border-left: 1px solid var(--line);
    }
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: var(--gap-3) var(--edge);
      border-bottom: 1px solid var(--line);
    }
    ol {
      overflow-y: auto;
      max-height: calc(100dvh - 170px);
    }
    li {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      gap: 2px var(--gap-3);
      padding: var(--gap-2) var(--edge);
      border-bottom: 1px solid var(--line);
      border-left: 3px solid var(--down);
    }
    .Buy {
      border-left-color: var(--up);
    }
    .amount {
      font-weight: 600;
    }
    .what {
      overflow: hidden;
      padding-left: 32px;
      font-size: var(--text-sm);
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .what button {
      margin-inline: 0.35em;
      font-weight: 600;
    }
    b {
      color: var(--down);
      font-weight: 500;
    }
    .Buy b {
      color: var(--up);
    }
    .when {
      font-size: var(--text-sm);
      text-align: right;
    }
    @media (max-width: 1200px) {
      :host {
        border-top: 1px solid var(--line);
        border-left: 0;
      }
    }
  `,
})
export class Tape {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(10);
  protected readonly panels = inject(Panels);
  protected readonly choices: { kind: WalletKind | null; label: string }[] = [
    { kind: null, label: 'All' },
    { kind: 'Smart', label: 'Smart money' },
    { kind: 'Kol', label: 'KOL' },
  ];
  protected readonly kind = signal<WalletKind | null>(null);
  protected readonly resource = rxResource({
    params: () => ({ kind: this.kind(), tick: this.tick() }),
    stream: ({ params }) => this.api.tape(params.kind, TAKE),
  });
  protected readonly rows = latestValue(this.resource, () => this.kind() ?? 'all');
}
