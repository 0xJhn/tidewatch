import { aSignal } from '../../../testing/fakes';
import { groupByDay, whyNoOutcome } from './signals-page';

const AT = Date.parse('2026-12-29T12:00:00Z');
const HOUR = 3_600_000;

it('explains a missing outcome', () => {
  expect(whyNoOutcome(aSignal(), 1, AT + 0.5 * HOUR)).toBe('In 30 min');
  expect(whyNoOutcome(aSignal(), 1, AT + 2 * HOUR)).toBe('No result');
  expect(whyNoOutcome(aSignal({ to: 'Fading' }), 1, AT)).toBe('–');
});

it('groups signals by day and keeps their order', () => {
  const groups = groupByDay([
    aSignal({ id: 'c', at: '2026-12-29T12:00:00' }),
    aSignal({ id: 'b', at: '2026-12-29T08:00:00' }),
    aSignal({ id: 'a', at: '2026-12-28T12:00:00' }),
  ]);
  expect(groups.map((group) => group.items.map((item) => item.id))).toEqual([['c', 'b'], ['a']]);
});
