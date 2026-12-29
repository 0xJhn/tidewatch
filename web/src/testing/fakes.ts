import { signal } from '@angular/core';
import { Subject } from 'rxjs';
import { RadarView, StageSignal, ThemeRow } from '../app/core/models';
import { FeedStatus, RadarFeed } from '../app/core/radar/radar-feed';

export class FakeFeed extends RadarFeed {
  readonly status = signal<FeedStatus>('connecting');
  readonly radarUpdated$ = new Subject<RadarView>();
  readonly signalRaised$ = new Subject<StageSignal>();
  starts = 0;

  start(): void {
    this.starts++;
  }
}

export const aTheme = (part: Partial<ThemeRow> = {}): ThemeRow => ({
  slug: 'ai',
  name: 'AI agents',
  icon: '🤖',
  stage: 'Heating',
  reason: '14 of 20 coins rising, 3.0x normal volume',
  rawVolumeH1: 200_000,
  trustedVolumeH1: 150_000,
  normalVolumeH1: 50_000,
  growth: 3,
  tokensRising: 14,
  tokenCount: 20,
  newTokensH24: 2,
  topTokenShare: 0.31,
  medianPriceChangeH1: 4.2,
  sparkline: [1, 2, 3],
  ...part,
});

export const aView = (asOf: string, part: Partial<RadarView> = {}): RadarView => ({
  asOf,
  isLive: true,
  tokensTracked: 10,
  rawVolumeH1: 100,
  trustedVolumeH1: 60,
  themes: [aTheme()],
  ...part,
});

export const aSignal = (part: Partial<StageSignal> = {}): StageSignal => ({
  id: '1',
  at: '2026-12-29T12:00:00Z',
  themeSlug: 'ai',
  themeName: 'AI agents',
  icon: '🤖',
  from: 'Steady',
  to: 'Heating',
  reason: 'Because',
  outcomes: [],
  ...part,
});
