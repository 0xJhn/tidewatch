import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Radar | TideWatch',
    loadComponent: () => import('./features/radar/radar-page').then((m) => m.RadarPage),
  },
  {
    path: 'desk',
    title: 'Desk | TideWatch',
    loadComponent: () => import('./features/desk/desk-page').then((m) => m.DeskPage),
  },
  {
    path: 'coins',
    title: 'Coins | TideWatch',
    loadComponent: () => import('./features/coins/coins-page').then((m) => m.CoinsPage),
  },
  {
    path: 'traders',
    title: 'Traders | TideWatch',
    loadComponent: () => import('./features/traders/traders-page').then((m) => m.TradersPage),
  },
  {
    path: 'calls',
    title: 'Calls | TideWatch',
    loadComponent: () => import('./features/calls/calls-page').then((m) => m.CallsPage),
  },
  {
    path: 'watchlist',
    title: 'Watchlist | TideWatch',
    loadComponent: () => import('./features/watchlist/watchlist-page').then((m) => m.WatchlistPage),
  },
  {
    path: 'signals',
    title: 'Signals | TideWatch',
    loadComponent: () => import('./features/signals/signals-page').then((m) => m.SignalsPage),
  },
  {
    path: 'report-card',
    title: 'Report card | TideWatch',
    loadComponent: () =>
      import('./features/report-card/report-card-page').then((m) => m.ReportCardPage),
  },
  {
    path: 'tokens',
    title: 'Tokens | TideWatch',
    loadComponent: () => import('./features/tokens/tokens-page').then((m) => m.TokensPage),
  },
  {
    path: 'themes',
    title: 'Themes | TideWatch',
    loadComponent: () => import('./features/themes/themes-page').then((m) => m.ThemesPage),
  },
  {
    path: 'system',
    title: 'System | TideWatch',
    loadComponent: () => import('./features/system/system-page').then((m) => m.SystemPage),
  },
  { path: '**', redirectTo: '' },
];
