import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { FakeFeed, aTheme, aView } from '../../../testing/fakes';
import { Panels } from '../../core/panels';
import { RadarFeed } from '../../core/radar/radar-feed';
import { RadarStore } from '../../core/radar/radar-store';
import { RadarPage } from './radar-page';

const NOW = '2026-12-29T12:00:00.000Z';
const TOKEN = {
  address: 'abc',
  symbol: 'WAVE',
  name: 'Wave',
  url: 'https://dexscreener.com/solana/abc',
  imageUrl: null,
  priceUsd: 1,
  priceChangeH1: 2,
  volumeH1: 3,
  liquidityUsd: 4,
  ageHours: 5,
  suspicion: 'Low',
  flags: [],
};

async function openTheme() {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([{ path: '', component: RadarPage }], withComponentInputBinding()),
      { provide: RadarFeed, useValue: new FakeFeed() },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const panels = TestBed.inject(Panels);
  TestBed.inject(RadarStore).start();
  http.expectOne('/api/radar').flush(aView(NOW));
  const harness = await RouterTestingHarness.create('/?theme=ai');
  http
    .expectOne((request) => request.url === '/api/radar/themes/ai')
    .flush({ ...aTheme(), asOf: NOW, history: [], tokens: [TOKEN] });
  await harness.fixture.whenStable();
  const row = harness.routeNativeElement!.querySelector('tw-theme-detail-panel tbody tr')!;
  const settle = () => harness.fixture.whenStable();
  return { row, panels, settle, router: TestBed.inject(Router) };
}

it.each(['button', 'td:nth-child(3)'])('opens a token over the radar from its %s', async (spot) => {
  const { row, router, panels, settle } = await openTheme();
  row.querySelector<HTMLElement>(spot)!.click();
  await settle();
  expect(router.url).toBe('/?theme=ai&token=abc');

  panels.close();
  await settle();
  expect(router.url).toBe('/?theme=ai');
});

it('leaves the theme open when Escape closes the token', async () => {
  const { row, router, panels, settle } = await openTheme();
  const escape = () => document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
  row.querySelector('button')!.click();
  await settle();
  escape();
  await settle();
  expect(router.url).toBe('/?theme=ai&token=abc');

  panels.close();
  await settle();
  escape();
  await settle();
  expect(router.url).toBe('/');
});
