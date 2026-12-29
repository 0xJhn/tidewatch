import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject, of } from 'rxjs';
import { DiscoveryApi } from '../../core/api/discovery-api';
import { TrustApi } from '../../core/api/trust-api';
import { Page, Token, TokenOrder } from '../../core/models';
import { RadarStore } from '../../core/radar/radar-store';
import { TokensPage } from './tokens-page';

const page = (...symbols: string[]): Page<Token> => ({
  total: symbols.length,
  items: symbols.map((symbol) => ({
    address: symbol,
    name: symbol,
    symbol,
    description: null,
    imageUrl: null,
    url: '',
    themeHint: null,
    pairCreatedAt: null,
    firstSeenAt: '',
    lastSeenAt: '',
    latest: null,
  })),
});

it('keeps the rows and the keyboard focus while the service sorts', async () => {
  const answers: Subject<Page<Token>>[] = [];
  const orders: (TokenOrder | null)[] = [];
  const tokens = (_: string, order: TokenOrder | null) => {
    orders.push(order);
    answers.push(new Subject());
    return answers.at(-1)!;
  };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: DiscoveryApi, useValue: { tokens } },
      { provide: TrustApi, useValue: { list: () => of({ items: [], total: 0 }) } },
      { provide: RadarStore, useValue: { live: signal(undefined) } },
    ],
  });
  const fixture = TestBed.createComponent(TokensPage);
  const root: HTMLElement = fixture.nativeElement;
  document.body.append(root);
  const symbols = () => [...root.querySelectorAll('td .link-btn')].map((b) => b.textContent.trim());
  const answer = async (...rows: string[]) => {
    answers.at(-1)!.next(page(...rows));
    answers.at(-1)!.complete();
    await fixture.whenStable();
  };
  fixture.detectChanges();
  await answer('A', 'B');

  const header = [...root.querySelectorAll<HTMLElement>('th button')].find((button) =>
    button.textContent.includes('Liquidity'),
  )!;
  header.focus();
  header.click();
  fixture.detectChanges();
  expect([symbols(), document.activeElement]).toEqual([['A', 'B'], header]);

  await answer('B', 'A');
  expect([symbols(), document.activeElement]).toEqual([['B', 'A'], header]);
  expect(orders.at(-1)).toMatchObject({ descending: true });
  root.remove();
});
