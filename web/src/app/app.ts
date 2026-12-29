import { Component, computed, inject } from '@angular/core';
import { IsActiveMatchOptions, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { dataSource } from './core/data-source';
import { AlertStore } from './core/alerts/alert-store';
import { Panels } from './core/panels';
import { RadarStore } from './core/radar/radar-store';
import { WatchStore } from './core/watch/watch-store';
import { CoinDrawer } from './features/coin/coin-drawer';
import { TokenDrawer } from './features/tokens/token-drawer';
import { TraderDrawer } from './features/traders/trader-drawer';
import { Logo } from './shared/ui/logo';

@Component({
  selector: 'tw-root',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    CoinDrawer,
    Logo,
    TokenDrawer,
    TraderDrawer,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly store = inject(RadarStore);
  protected readonly panels = inject(Panels);
  private readonly alerts = inject(AlertStore);
  private readonly watch = inject(WatchStore);
  protected readonly isDemo = dataSource.isDemo;
  /** A selected theme or token sits in the query, and shouldn't switch the tab off. */
  protected readonly samePath: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    fragment: 'ignored',
    matrixParams: 'ignored',
  };
  /** `news` counts what happened since the page was last open. */
  protected readonly links = [
    { path: '/', label: 'Radar' },
    { path: '/desk', label: 'Desk', news: this.alerts.unseen },
    { path: '/coins', label: 'Coins' },
    { path: '/traders', label: 'Traders' },
    { path: '/calls', label: 'Calls' },
    { path: '/watchlist', label: 'Watchlist', news: this.watch.unseen },
    { path: '/signals', label: 'Signals', news: this.store.unseenSignals },
    { path: '/report-card', label: 'Report card' },
    { path: '/tokens', label: 'Tokens' },
    { path: '/themes', label: 'Themes' },
    { path: '/system', label: 'System' },
  ];
  protected readonly connection = computed(() => {
    if (this.store.connection() === 'live') return { state: 'on', text: 'Connected' };
    if (this.store.error()) return { state: 'off', text: 'Offline, retrying' };
    return this.store.live()
      ? { state: 'slow', text: 'Checking every 20 s' }
      : { state: 'slow', text: 'Connecting' };
  });

  constructor() {
    this.store.start();
  }
}
