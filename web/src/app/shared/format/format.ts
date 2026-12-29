const DASH = '–';
const SUBSCRIPT = '₀₁₂₃₄₅₆₇₈₉';
const UNITS: [number, string][] = [
  [1e9, 'B'],
  [1e6, 'M'],
  [1e3, 'K'],
];

type Maybe = number | null | undefined;

const threeDigits = (value: number): string =>
  value.toFixed(value >= 99.95 ? 0 : value >= 9.995 ? 1 : 2);

/** $4.12M, $930K, $12.4 */
export function usd(value: Maybe): string {
  if (value === null || value === undefined) return DASH;
  const sign = value < 0 ? '-' : '';
  const size = Math.abs(value);
  // 999,950 would print as "1000K", so it moves up a unit.
  const unit = UNITS.find(([scale]) => size >= scale * 0.9995);
  return unit ? `${sign}$${threeDigits(size / unit[0])}${unit[1]}` : `${sign}$${size.toFixed(0)}`;
}

/** Tiny prices show how many zeros follow the point: $0.0₅234 */
export function price(value: Maybe): string {
  if (value === null || value === undefined) return DASH;
  if (value === 0) return '$0';
  if (value >= 1000) return `$${Math.round(value).toLocaleString('en-US')}`;
  if (value >= 1) return `$${value.toFixed(2)}`;
  const [digits = '', exponent = '0'] = value.toExponential(2).split('e');
  const zeros = -Number(exponent) - 1;
  const significant = digits.replace('.', '');
  if (zeros < 3) return `$0.${'0'.repeat(zeros)}${significant}`;
  const count = [...String(zeros)].map((digit) => SUBSCRIPT[Number(digit)]).join('');
  return `$0.0${count}${significant}`;
}

/** +4.2%, -12% */
export function change(value: Maybe): string {
  if (value === null || value === undefined) return DASH;
  const text = Math.abs(value) >= 100 ? value.toFixed(0) : value.toFixed(1);
  if (Number(text) === 0) return '0.0%';
  return `${value > 0 ? '+' : ''}${text}%`;
}

/** 3.0x normal, or 2.0x what it was */
export function times(value: Maybe): string {
  if (value === null || value === undefined) return DASH;
  return `${value.toFixed(value >= 10 ? 0 : 1)}x`;
}

/** 0.31 -> 31% */
export function share(value: Maybe): string {
  return value === null || value === undefined ? DASH : `${Math.round(value * 100)}%`;
}

export function count(value: Maybe): string {
  return value === null || value === undefined ? DASH : value.toLocaleString('en-US');
}

/** 45 s, 12 min, 3 h, 5 d */
export function duration(ms: number): string {
  const seconds = Math.max(0, Math.round(ms / 1000));
  if (seconds < 60) return `${seconds} s`;
  if (seconds < 3600) return `${Math.floor(seconds / 60)} min`;
  if (seconds < 172_800) return `${Math.floor(seconds / 3600)} h`;
  return `${Math.floor(seconds / 86_400)} d`;
}

export function ago(iso: string | null | undefined, now: number): string {
  if (!iso) return 'never';
  const passed = now - Date.parse(iso);
  return passed < 5000 ? 'just now' : `${duration(passed)} ago`;
}

export function ageFromHours(hours: Maybe): string {
  return hours === null || hours === undefined ? DASH : duration(hours * 3_600_000);
}

export function clockTime(at: string | number): string {
  return new Date(at).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
}

export function dayAndTime(at: string | number): string {
  const day = new Date(at).toLocaleDateString('en-GB', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
  });
  return `${day} ${clockTime(at)}`;
}

/** 7xKX…gAsU */
export function shortAddress(address: string): string {
  return address.length > 10 ? `${address.slice(0, 4)}…${address.slice(-4)}` : address;
}
