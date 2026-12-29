import { Component, computed, inject, input } from '@angular/core';
import { Clock } from '../../core/clock';
import { RadarView } from '../../core/models';
import { RadarStore } from '../../core/radar/radar-store';
import { FormatPipe } from '../../shared/format/format-pipe';
import { ago } from '../../shared/format/format';
import { STAGE_ORDER } from '../../shared/format/stage';
import { Flash } from '../../shared/motion/flash';
import { StageBadge } from '../../shared/ui/stage-badge';

const STALE_MS = 5 * 60_000;

@Component({
  selector: 'tw-status-strip',
  imports: [FormatPipe, Flash, StageBadge],
  template: `
    <span class="mode" [class.stale]="isStale()">
      <b>{{ store.isRewound() ? 'Rewound' : isStale() ? 'Out of date' : 'Live' }}</b>
      <span class="muted">{{ store.isRewound() ? 'recorded' : 'updated' }} {{ age() }}</span>
    </span>
    <span>
      <b class="num" [twFlash]="view().tokensTracked">{{ view().tokensTracked | fmt: 'count' }}</b>
      <span class="muted">tokens tracked</span>
    </span>
    <span>
      <b class="num" [twFlash]="view().trustedVolumeH1">{{
        view().trustedVolumeH1 | fmt: 'usd'
      }}</b>
      <span class="muted">trusted of</span>
      <span class="num" [twFlash]="view().rawVolumeH1">{{ view().rawVolumeH1 | fmt: 'usd' }}</span>
      <span class="muted">raw, last hour</span>
    </span>
    @if (discounted() !== null) {
      <span>
        <b class="num">{{ discounted() | fmt: 'share' }}</b>
        <span class="muted">discounted</span>
      </span>
    }
    <span class="stages">
      @for (group of stages(); track group.stage) {
        <span
          ><tw-stage [stage]="group.stage" /><b class="num">{{ group.count }}</b></span
        >
      }
    </span>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--gap-2) var(--gap-5);
      min-height: 38px;
      padding: 0 var(--edge);
      overflow-x: auto;
      border-bottom: 1px solid var(--line);
      font-size: var(--text-sm);
      white-space: nowrap;
      scrollbar-width: none;
    }
    :host > span {
      display: inline-flex;
      align-items: baseline;
      gap: 5px;
    }
    b {
      font-weight: 650;
    }
    .num {
      font-size: var(--text-md);
    }
    .mode {
      padding-left: var(--gap-3);
      border-left: 4px solid var(--signal);
    }
    .stale {
      border-color: var(--warn);
    }
    :host > .stages {
      align-items: center;
      gap: var(--gap-4);
      margin-left: auto;
    }
    .stages > span {
      display: flex;
      align-items: center;
      gap: 6px;
    }
  `,
})
export class StatusStrip {
  readonly view = input.required<RadarView>();
  protected readonly store = inject(RadarStore);
  private readonly clock = inject(Clock);

  protected readonly age = computed(() => ago(this.view().asOf, this.clock.now()));
  protected readonly isStale = computed(
    () => !this.store.isRewound() && this.clock.now() - Date.parse(this.view().asOf) > STALE_MS,
  );
  protected readonly discounted = computed(() => {
    const { rawVolumeH1: raw, trustedVolumeH1: trusted } = this.view();
    return raw > 0 ? 1 - trusted / raw : null;
  });
  protected readonly stages = computed(() =>
    STAGE_ORDER.map((stage) => ({
      stage,
      count: this.view().themes.filter((theme) => theme.stage === stage).length,
    })).filter((group) => group.count > 0),
  );
}
