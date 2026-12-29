import { Component, computed, inject, input, output } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { FlowApi } from '../../core/api/flow-api';
import { duration, shortAddress } from '../../shared/format/format';
import { WALLET_KINDS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { Avatar } from '../../shared/ui/avatar';
import { CheckList } from '../../shared/ui/check-list';
import { CopyButton } from '../../shared/ui/copy-button';
import { Drawer } from '../../shared/ui/drawer';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';
import { TradeList } from '../../shared/ui/trade-list';
import { traderWords } from '../../shared/words/words';
import { followable } from './followable';

@Component({
  selector: 'tw-trader-drawer',
  imports: [Avatar, CheckList, CopyButton, Drawer, FormatPipe, Notice, StateBadge, TradeList],
  templateUrl: './trader-drawer.html',
  styleUrl: '../coin/sheet.scss',
})
export class TraderDrawer {
  readonly wallet = input.required<string>();
  readonly closed = output<void>();
  private readonly api = inject(FlowApi);

  protected readonly kinds = WALLET_KINDS;
  protected readonly resource = rxResource({
    params: () => ({ wallet: this.wallet() }),
    stream: ({ params }) => this.api.trader(params.wallet),
  });
  protected readonly profile = latestValue(this.resource, this.wallet);
  protected readonly name = computed(
    () => this.profile()?.row.trader.name ?? shortAddress(this.wallet()),
  );
  protected readonly verdict = computed(() => followable(this.profile()?.row.checks ?? []));
  protected readonly xUrl = computed(() => {
    const handle = this.profile()?.row.trader.xHandle;
    return handle && /^\w{1,15}$/.test(handle) ? `https://x.com/${handle}` : null;
  });
  protected readonly gmgnUrl = computed(
    () => `https://gmgn.ai/sol/address/${encodeURIComponent(this.wallet())}`,
  );
  protected readonly copyWallet = () => this.wallet();
  protected readonly words = () => this.api.trader(this.wallet()).pipe(map(traderWords));

  protected hold(seconds: number | null | undefined): string {
    return seconds ? duration(seconds * 1000) : '–';
  }
}
