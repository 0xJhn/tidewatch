import { ago, change, duration, price, share, times, usd } from './format';
import { webUrl } from './safe-url';
import { wilson } from './wilson';

describe('usd', () => {
  it.each([
    [0, '$0'],
    [12.4, '$12'],
    [930, '$930'],
    [1234, '$1.23K'],
    [99_960, '$100K'],
    [999_950, '$1.00M'],
    [4_120_000, '$4.12M'],
    [12_300_000_000, '$12.3B'],
    [-1500, '-$1.50K'],
    [null, '–'],
  ])('prints %s as %s', (value, text) => expect(usd(value)).toBe(text));
});

describe('price', () => {
  it.each([
    [0, '$0'],
    [97_500, '$97,500'],
    [1.5, '$1.50'],
    [0.5, '$0.500'],
    [0.009862, '$0.00986'],
    [0.000234, '$0.0₃234'],
    [0.00000000001234, '$0.0₁₀123'],
    [null, '–'],
  ])('prints %s as %s', (value, text) => expect(price(value)).toBe(text));
});

describe('change', () => {
  it.each([
    [4.24, '+4.2%'],
    [-12, '-12.0%'],
    [250.4, '+250%'],
    [0.01, '0.0%'],
    [-0.04, '0.0%'],
    [null, '–'],
  ])('prints %s as %s', (value, text) => expect(change(value)).toBe(text));
});

it('prints growth and shares', () => {
  expect(times(3)).toBe('3.0x');
  expect(times(14.6)).toBe('15x');
  expect(times(null)).toBe('–');
  expect(share(0.314)).toBe('31%');
});

it('prints durations and ages in one unit', () => {
  expect(duration(45_000)).toBe('45 s');
  expect(duration(90 * 60_000)).toBe('1 h');
  expect(duration(72 * 3_600_000)).toBe('3 d');
  expect(ago(null, 0)).toBe('never');
  expect(ago('1970-01-01T00:00:00Z', 60_000)).toBe('1 min ago');
  expect(ago('1970-01-01T00:00:10Z', 0)).toBe('just now');
});

describe('webUrl', () => {
  it.each(['javascript:alert(1)', 'data:text/html,x', '//no-scheme', 'nonsense', '', null])(
    'refuses %s',
    (value) => expect(webUrl(value)).toBeNull(),
  );

  it('accepts web links', () =>
    expect(webUrl('https://dexscreener.com/solana/x')).toBe('https://dexscreener.com/solana/x'));
});

describe('wilson', () => {
  it('stays wide when there is little to go on', () => {
    const few = wilson(3, 3)!;
    const many = wilson(300, 300)!;
    expect(few.low).toBeLessThan(0.5);
    expect(few.high).toBe(1);
    expect(many.low).toBeGreaterThan(0.95);
  });

  it('has nothing to say about nothing', () => expect(wilson(0, 0)).toBeNull());
});
