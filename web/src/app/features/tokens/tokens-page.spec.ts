import { indexFlagged } from './tokens-page';

const score = (tokenAddress: string) => ({
  tokenAddress,
  suspicion: 'High' as const,
  trustedShare: 0,
  flags: [],
  uniqueTradersH1: null,
  deepCheckedAt: null,
  scoredAt: '2026-12-29T12:00:00Z',
});

it('only calls a token "not flagged" when every flagged token is known', () => {
  const all = indexFlagged([
    { items: [score('a')], total: 1 },
    { items: [], total: 0 },
  ]);
  expect([all.byAddress.has('a'), all.isComplete]).toEqual([true, true]);
  expect(indexFlagged([{ items: [score('a')], total: 201 }]).isComplete).toBe(false);
});
