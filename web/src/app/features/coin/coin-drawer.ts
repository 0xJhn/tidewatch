import { Component, computed, inject, input, output } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { CoinsApi } from '../../core/api/coins-api';
import { Clock } from '../../core/clock';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FLOW_STATES, VERDICTS } from '../../shared/format/flow-state';
import { FormatPipe } from '../../shared/format/format-pipe';
import { webUrl } from '../../shared/format/safe-url';
import { latestValue } from '../../shared/latest-value';
import { Avatar } from '../../shared/ui/avatar';
import { CheckList } from '../../shared/ui/check-list';
import { CopyButton } from '../../shared/ui/copy-button';
import { Delta } from '../../shared/ui/delta';
import { Drawer } from '../../shared/ui/drawer';
import { Notice } from '../../shared/ui/notice';
import { StateBadge } from '../../shared/ui/state-badge';
import { TradeList } from '../../shared/ui/trade-list';
import { WatchButton } from '../../shared/ui/watch-button';
import { coinWords } from '../../shared/words/words';
import { CoinChartSection } from './coin-chart-section';
import { CoinWallets } from './coin-wallets';
import { CreatorSection } from './creator-section';

/** Everything known about one coin: what's wrong with it, who is in it, and who made it. */
@Component({
  selector: 'tw-coin-drawer',
  imports: [
    AgoPipe,
    Avatar,
    CheckList,
    CoinChartSection,
    CoinWallets,
    CopyButton,
    CreatorSection,
    Delta,
    Drawer,
    FormatPipe,
    Notice,
    StateBadge,
    TradeList,
    WatchButton,
  ],
  templateUrl: './coin-drawer.html',
  styleUrl: './sheet.scss',
})
export class CoinDrawer {
  readonly address = input.required<string>();
  readonly closed = output<void>();
  private readonly api = inject(CoinsApi);
  private readonly tick = inject(Clock).every(30);

  protected readonly states = FLOW_STATES;
  protected readonly verdicts = VERDICTS;
  protected readonly resource = rxResource({
    params: () => ({ address: this.address(), tick: this.tick() }),
    stream: ({ params }) => this.api.coin(params.address),
  });
  protected readonly dossier = latestValue(this.resource, this.address);
  protected readonly card = computed(() => this.dossier()?.card);
  protected readonly links = computed(() => {
    const coin = this.card()?.coin;
    return [
      { label: 'GMGN', url: `https://gmgn.ai/sol/token/${encodeURIComponent(this.address())}` },
      { label: 'X', url: webUrl(coin?.xUrl) },
      { label: 'Website', url: webUrl(coin?.website) },
      { label: 'Telegram', url: webUrl(coin?.telegram) },
    ].filter((link): link is { label: string; url: string } => !!link.url);
  });
  protected readonly copyAddress = () => this.address();
  protected readonly words = () => this.api.coin(this.address()).pipe(map(coinWords));
}
