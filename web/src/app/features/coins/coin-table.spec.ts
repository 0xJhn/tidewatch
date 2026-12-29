import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { aCard } from '../../../testing/flow-fakes';
import { CoinsApi } from '../../core/api/coins-api';
import { CoinTable } from './coin-table';

async function setup() {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: CoinsApi, useValue: {} }],
  });
  const fixture = TestBed.createComponent(CoinTable);
  fixture.componentRef.setInput('cards', [
    aCard({ address: 'a', symbol: 'OLD', createdAt: '2026-01-01T00:00:00Z' }),
    aCard(
      { address: 'b', symbol: 'YOUNG', createdAt: '2026-12-01T00:00:00Z' },
      {
        inspection: {
          verdict: 'Risky',
          checks: [
            { code: 'x', label: 'Real volume', level: 'Fail', detail: 'Faked' },
            { code: 'y', label: 'Liquidity', level: 'Pass', detail: 'Enough' },
          ],
        },
      },
    ),
    aCard({ address: 'c', symbol: 'NOBODY KNOWS' }),
  ]);
  await fixture.whenStable();
  return { fixture, page: fixture.nativeElement as HTMLElement };
}

const symbols = (page: HTMLElement) =>
  [...page.querySelectorAll('tw-coin-name button')].map((button) => button.textContent.trim());

it("keeps GMGN's order until a column is chosen", async () => {
  const { fixture, page } = await setup();
  expect(symbols(page)).toEqual(['OLD', 'YOUNG', 'NOBODY KNOWS']);
  const age = [...page.querySelectorAll('th button')].find((b) => b.textContent.includes('Age'));
  (age as HTMLElement).click();
  await fixture.whenStable();
  expect(symbols(page)).toEqual(['OLD', 'YOUNG', 'NOBODY KNOWS']);
  (age as HTMLElement).click();
  await fixture.whenStable();
  expect(symbols(page)).toEqual(['YOUNG', 'OLD', 'NOBODY KNOWS']);
});

it('says why a coin is risky, and leaves out what is fine', async () => {
  const { page } = await setup();
  const badge = [...page.querySelectorAll('tw-state span')].find((s) =>
    s.textContent.includes('Risky'),
  );
  badge!.dispatchEvent(new Event('focus'));
  const tip = document.querySelector('.tip')?.textContent;
  expect(tip).toContain('Real volume: Faked.');
  expect(tip).not.toContain('Liquidity');
  badge!.dispatchEvent(new Event('blur'));
});
