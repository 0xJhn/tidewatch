import { Component, computed, input, output } from '@angular/core';
import { ThemeRow } from '../../core/models';
import { Sparkline } from '../../shared/charts/sparkline';
import { FormatPipe } from '../../shared/format/format-pipe';
import { STAGES, STAGE_ORDER } from '../../shared/format/stage';
import { Flash } from '../../shared/motion/flash';
import { Glide } from '../../shared/motion/glide';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, sortRows } from '../../shared/sort/sorting';
import { Delta } from '../../shared/ui/delta';
import { StageBadge } from '../../shared/ui/stage-badge';
import { Tip } from '../../shared/ui/tip';
import { VolumeBar } from '../../shared/ui/volume-bar';

const COLUMNS = {
  name: (theme) => theme.name,
  stage: (theme) => -STAGE_ORDER.indexOf(theme.stage),
  growth: (theme) => theme.growth,
  volume: (theme) => theme.trustedVolumeH1,
  rising: (theme) => theme.tokensRising / (theme.tokenCount || 1),
  price: (theme) => theme.medianPriceChangeH1,
  topToken: (theme) => theme.topTokenShare,
  fresh: (theme) => theme.newTokensH24,
} satisfies Columns<ThemeRow>;

@Component({
  selector: 'tw-theme-table',
  imports: [Delta, Flash, FormatPipe, Glide, SortHeader, Sparkline, StageBadge, Tip, VolumeBar],
  templateUrl: './theme-table.html',
  styleUrl: './theme-table.scss',
})
export class ThemeTable {
  readonly themes = input.required<ThemeRow[]>();
  readonly selected = input<string | null>(null);
  readonly picked = output<string>();

  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly rows = computed(() => sortRows(this.themes(), COLUMNS, this.sorting.order()));
  protected readonly order = computed(() =>
    this.rows()
      .map((theme) => theme.slug)
      .join(),
  );
  protected readonly stages = STAGE_ORDER.map((stage) => STAGES[stage]);
}
