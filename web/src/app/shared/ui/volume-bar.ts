import { Component, computed, input } from '@angular/core';
import { usd } from '../format/format';

/** Raw volume as a whole: solid water is trusted, hatched foam is what we discounted. */
@Component({
  selector: 'tw-volume-bar',
  template: `
    <div class="bar" role="img" [attr.aria-label]="label()">
      <i class="trusted" [style.width.%]="share() * 100"></i>
      <i class="foam"></i>
    </div>
  `,
  styles: `
    :host {
      display: block;
    }
    .bar {
      display: flex;
      gap: 2px;
      height: 8px;
    }
    i {
      display: block;
      min-width: 0;
    }
    .trusted {
      border-radius: 2px 0 0 2px;
      background: var(--signal-fill);
      transition: width 700ms var(--ease-water);
    }
    .foam {
      flex: 1;
      border-radius: 0 2px 2px 0;
      background: repeating-linear-gradient(-55deg, var(--foam) 0 1.5px, transparent 1.5px 5px);
    }
  `,
})
export class VolumeBar {
  readonly raw = input.required<number>();
  readonly trusted = input.required<number>();
  protected readonly share = computed(() =>
    this.raw() > 0 ? Math.min(1, Math.max(0, this.trusted() / this.raw())) : 0,
  );
  protected readonly label = computed(
    () =>
      `${usd(this.trusted())} trusted of ${usd(this.raw())} raw, ${Math.round(this.share() * 100)}%`,
  );
}
