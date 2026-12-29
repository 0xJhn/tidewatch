import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { Panels } from '../../core/panels';
import { latestValue } from '../../shared/latest-value';
import { FlowNotice } from '../../shared/ui/flow-notice';

/** Words that many different people suddenly launch coins with: a story before it has a theme. */
@Component({
  selector: 'tw-word-waves',
  imports: [FlowNotice],
  template: `
    <h2>New words <span class="faint">that many launches of the last 30 minutes share</span></h2>
    @if (words()?.length) {
      <ul>
        @for (wave of words(); track wave.word) {
          <li>
            <strong>{{ wave.word }}</strong>
            <span class="num">{{ wave.coins }} coins</span>
            <span class="faint">{{
              wave.coinsBefore ? 'up from ' + wave.coinsBefore : 'none before'
            }}</span>
            @if (wave.biggest[0]; as coin) {
              <span class="muted"
                >biggest
                <button type="button" class="link-btn" (click)="panels.openCoin(coin.address)">
                  {{ coin.symbol }}
                </button></span
              >
            }
          </li>
        }
      </ul>
    } @else if (words()) {
      <tw-flow-notice [slim]="true" title="No word stands out"
        >It takes three different creators within half an hour.</tw-flow-notice
      >
    }
  `,
  styleUrl: './desk-section.scss',
  styles: `
    ul {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(190px, 1fr));
      gap: var(--gap-4);
      padding: var(--gap-2) var(--edge) var(--gap-4);
    }
    li {
      display: grid;
      padding-left: var(--gap-3);
      border-left: 2px solid var(--line-strong);
    }
    .link-btn {
      margin-left: 0.35em;
      font-weight: 600;
    }
    strong {
      overflow: hidden;
      font-size: var(--text-lg);
      text-overflow: ellipsis;
    }
  `,
})
export class WordWaves {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(60);
  protected readonly panels = inject(Panels);
  protected readonly words = latestValue(
    rxResource({ params: () => ({ tick: this.tick() }), stream: () => this.api.words() }),
    () => 'words',
  );
}
