import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { RadarStore } from '../../core/radar/radar-store';
import { TideHistory } from '../../core/radar/tide-history';
import { areaPath, linear, nearest, smoothPath } from '../../shared/charts/scale';
import { ago, clockTime, dayAndTime, usd } from '../../shared/format/format';
import { Clock } from '../../core/clock';
import { measuredWidth } from '../../shared/motion/measured-width';
import { Logo } from '../../shared/ui/logo';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const HEIGHT = 172;
const FLOOR = 150;
const TOP = 40;
/** Room at both ends for the rider. The range input's thumb is twice this wide, so they line up. */
const PAD = 28;

const SPANS = [
  { label: '6 h', hours: 6 },
  { label: '24 h', hours: 24 },
  { label: 'All', hours: Infinity },
];

/** Total volume as a water line, which doubles as the rewind scrubber. */
@Component({
  selector: 'tw-tide',
  imports: [Logo],
  templateUrl: './tide.html',
  styleUrl: './tide.scss',
})
export class Tide {
  protected readonly store = inject(RadarStore);
  private readonly history = inject(TideHistory);
  private readonly clock = inject(Clock);

  protected readonly spans = SPANS;
  protected readonly hours = signal(24);
  protected readonly height = HEIGHT;
  protected readonly floor = FLOOR;
  protected readonly width = measuredWidth(1200);

  protected readonly range = computed(() => {
    const line = this.store.timeline();
    if (!line) return null;
    const to = Date.parse(line.to);
    const from = Math.max(Date.parse(line.from), to - this.hours() * HOUR);
    return to - from < MINUTE ? null : { from, to, minutes: Math.ceil((to - from) / MINUTE) };
  });

  protected readonly x = computed(() => {
    const range = this.range();
    return linear([range?.from ?? 0, range?.to ?? 1], [PAD, this.width() - PAD]);
  });
  private readonly points = computed(() => {
    const range = this.range();
    if (!range) return [];
    return this.history.points().filter((p) => p.at >= range.from && p.at <= range.to);
  });
  private readonly y = computed(() =>
    linear([0, Math.max(1, ...this.points().map((point) => point.raw))], [FLOOR, TOP]),
  );

  protected readonly water = computed(() => {
    const [x, y] = [this.x(), this.y()];
    const points = this.points();
    const trusted = points.map((point) => ({ x: x(point.at), y: y(point.trusted) }));
    const raw = points.map((point) => ({ x: x(point.at), y: y(point.raw) }));
    const surface = smoothPath(trusted);
    const crest = smoothPath(raw);
    return {
      surface,
      crest,
      body: areaPath(surface, trusted, FLOOR),
      foam: areaPath(crest, raw, FLOOR),
    };
  });

  protected readonly marks = computed(() => {
    const range = this.range();
    if (!range) return [];
    const step = [1, 2, 3, 6, 12, 24, 48, 96, 168].find(
      (h) => (range.to - range.from) / (h * HOUR) <= 9,
    );
    if (!step) return [];
    // Whole local hours, so the axis reads 12:00, 15:00, 18:00.
    const first = new Date(range.from);
    first.setMinutes(0, 0, 0);
    first.setHours(Math.ceil((first.getHours() + 1) / step) * step);
    const marks: { x: number; text: string }[] = [];
    for (let at = first.getTime(); at < range.to; at += step * HOUR) {
      const x = this.x()(at);
      if (x > PAD + 24 && x < this.width() - PAD - 60) {
        marks.push({ x, text: step >= 24 ? dayAndTime(at) : clockTime(at) });
      }
    }
    return marks;
  });

  protected readonly minute = computed(() => {
    const range = this.range();
    const at = this.store.rewoundTo();
    if (!range || !at) return range?.minutes ?? 0;
    return Math.max(0, Math.round((Date.parse(at) - range.from) / MINUTE));
  });

  protected readonly rider = computed(() => {
    const at = this.store.rewoundTo();
    const time = at ? Date.parse(at) : (this.range()?.to ?? 1);
    const point = this.pointAt(time);
    const x = Math.max(PAD, this.x()(time));
    return {
      x,
      y: point ? this.y()(point.trusted) : FLOOR,
      flip: x > this.width() / 2,
      time: at ? dayAndTime(at) : 'Now',
      trusted: usd(point?.trusted),
    };
  });

  protected readonly hovered = signal<number | null>(null);
  protected readonly hover = computed(() => {
    const at = this.hovered();
    const point = at === null ? undefined : this.pointAt(at);
    if (!point) return null;
    const x = Math.max(PAD, this.x()(point.at));
    return {
      x,
      y: this.y()(point.trusted),
      flip: x > this.width() / 2,
      time: dayAndTime(point.at),
      trusted: usd(point.trusted),
      raw: usd(point.raw),
    };
  });

  protected readonly rewoundText = computed(() => {
    const at = this.store.rewoundTo();
    return at ? `${dayAndTime(at)}, ${ago(at, this.clock.now())}` : '';
  });
  protected readonly spoken = computed(() =>
    this.store.isRewound() ? `Rewound to ${this.rewoundText()}` : 'Live',
  );

  constructor() {
    // Live updates extend the line themselves, so history is only fetched when the span changes.
    const isReady = computed(() => this.range() !== null);
    effect(() => {
      this.hours();
      const range = isReady() ? untracked(this.range) : null;
      if (range) untracked(() => this.history.load(range.from, range.to));
    });
  }

  protected scrub(event: Event): void {
    const range = this.range();
    const minute = Number((event.target as HTMLInputElement).value);
    if (!range) return;
    this.hovered.set(null);
    if (minute >= range.minutes) this.store.backToLive();
    else this.store.rewind(new Date(range.from + minute * MINUTE).toISOString());
  }

  protected point(event: PointerEvent): void {
    const range = this.range();
    if (!range || event.buttons) return;
    const box = (event.currentTarget as Element).getBoundingClientRect();
    const part = (event.clientX - box.left - PAD) / (box.width - 2 * PAD);
    this.hovered.set(range.from + part * (range.to - range.from));
  }

  private pointAt(time: number) {
    const points = this.points();
    return points[
      nearest(
        points.map((point) => point.at),
        time,
      )
    ];
  }
}
