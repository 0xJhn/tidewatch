import { Component, computed, input, signal } from '@angular/core';
import { Stage } from '../../core/models';
import { clockTime, dayAndTime } from '../format/format';
import { STAGES } from '../format/stage';
import { measuredWidth } from '../motion/measured-width';
import { areaPath, linePath, linear, nearest, ticks } from './scale';

export interface Series {
  name: string;
  values: (number | null)[];
  /** Main series get the signal colour and a wash; context series stay grey. */
  main: boolean;
}

export interface History {
  times: string[];
  series: Series[];
  stages?: Stage[];
}

const HEIGHT = 190;
const TOP = 10;
const FLOOR = 158;
const DIGIT_WIDTH = 6.4;
const RIGHT = 12;

@Component({
  selector: 'tw-history-chart',
  templateUrl: './history-chart.html',
  styleUrl: './history-chart.scss',
})
export class HistoryChart {
  readonly label = input.required<string>();
  readonly data = input.required<History>();
  readonly format = input.required<(value: number | null) => string>();

  protected readonly height = HEIGHT;
  protected readonly top = TOP;
  protected readonly floor = FLOOR;
  protected readonly width = measuredWidth(420);
  protected readonly right = computed(() => this.width() - RIGHT);
  protected readonly when = dayAndTime;
  protected readonly stages = STAGES;

  private readonly instants = computed(() => this.data().times.map((time) => Date.parse(time)));
  private readonly x = computed(() => {
    const instants = this.instants();
    return linear([instants[0] ?? 0, instants.at(-1) ?? 1], [this.left(), this.right()]);
  });
  private readonly axis = computed(() =>
    ticks(Math.max(0, ...this.data().series.flatMap((series) => series.values.map((v) => v ?? 0)))),
  );
  /** Room for the longest axis label. */
  protected readonly left = computed(
    () => 12 + DIGIT_WIDTH * Math.max(...this.axis().map((value) => this.format()(value).length)),
  );
  private readonly y = computed(() => linear([0, this.axis().at(-1) || 1], [FLOOR, TOP]));

  protected readonly grid = computed(() =>
    this.axis().map((value) => ({ y: this.y()(value), text: this.format()(value) })),
  );
  protected readonly timeMarks = computed(() => {
    const instants = this.instants();
    const from = instants[0];
    const to = instants.at(-1);
    if (from === undefined || to === undefined || from === to) return [];
    return [0, 0.5, 1].map((part) => ({
      x: this.left() + (this.right() - this.left()) * part,
      text: clockTime(from + (to - from) * part),
      anchor: part === 0 ? 'start' : part === 1 ? 'end' : 'middle',
    }));
  });
  protected readonly lines = computed(() =>
    this.data()
      .series.map((series) => {
        const dots = series.values.flatMap((value, i) =>
          value === null ? [] : [{ x: this.x()(this.instants()[i]!), y: this.y()(value) }],
        );
        const line = linePath(dots);
        return { ...series, line, area: series.main ? areaPath(line, dots, FLOOR) : '' };
      })
      .sort((a, b) => Number(a.main) - Number(b.main)),
  );
  /** Neighbouring points with the same stage become one coloured run under the plot. */
  protected readonly runs = computed(() => {
    const stages = this.data().stages ?? [];
    const runs: { stage: Stage; from: number; to: number }[] = [];
    stages.forEach((stage, i) => {
      const from = this.x()(this.instants()[i]!);
      const to = i + 1 < stages.length ? this.x()(this.instants()[i + 1]!) : this.right();
      const last = runs.at(-1);
      if (last?.stage === stage) last.to = to;
      else runs.push({ stage, from, to });
    });
    return runs;
  });

  protected readonly picked = signal<number | null>(null);
  protected readonly reading = computed(() => {
    const index = this.picked();
    const time = index === null ? undefined : this.data().times[index];
    if (index === null || time === undefined) return null;
    const x = this.x()(Date.parse(time));
    const stage = this.data().stages?.[index];
    return {
      x,
      flip: x > this.width() * 0.6,
      time: dayAndTime(time),
      stage: stage ? STAGES[stage].label : null,
      rows: this.data().series.map((series) => {
        const value = series.values[index] ?? null;
        return {
          ...series,
          text: this.format()(value),
          y: value === null ? null : this.y()(value),
        };
      }),
    };
  });

  protected point(event: PointerEvent): void {
    const box = (event.currentTarget as Element).getBoundingClientRect();
    const marks = this.instants().map(this.x());
    if (marks.length) this.picked.set(nearest(marks, event.clientX - box.left));
  }

  protected step(event: Event, by: number): void {
    event.preventDefault();
    const last = this.data().times.length - 1;
    this.picked.update((index) => Math.min(last, Math.max(0, (index ?? last) + by)));
  }
}
