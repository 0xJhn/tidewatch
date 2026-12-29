import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { CoinsApi } from '../../core/api/coins-api';
import { CandleSize } from '../../core/models';
import { History, HistoryChart } from '../../shared/charts/history-chart';
import { price } from '../../shared/format/format';
import { latestValue } from '../../shared/latest-value';
import { Notice } from '../../shared/ui/notice';

@Component({
  selector: 'tw-coin-chart-section',
  imports: [HistoryChart, Notice],
  template: `
    <section>
      <div class="bar">
        <h3>{{ chart()?.reading?.pattern ?? 'Price' }}</h3>
        <div class="segments" role="group" aria-label="Candle size">
          @for (choice of sizes; track choice.size) {
            <button
              type="button"
              [attr.aria-pressed]="size() === choice.size"
              (click)="size.set(choice.size)"
            >
              {{ choice.label }}
            </button>
          }
        </div>
      </div>
      @if (chart()?.reading; as reading) {
        <p class="line muted">{{ reading.meaning }}</p>
      }
      @if ((chart()?.candles?.length ?? 0) > 1) {
        <tw-history-chart [data]="history()" [format]="price" [label]="'Price of ' + symbol()" />
      } @else if (resource.error()) {
        <tw-notice [slim]="true" [failure]="resource.error()" (retry)="resource.reload()" />
      } @else {
        <p class="muted">{{ chart() ? 'Too new to draw.' : 'Fetching the chart' }}</p>
      }
    </section>
  `,
  styleUrl: './sheet.scss',
})
export class CoinChartSection {
  readonly address = input.required<string>();
  readonly symbol = input.required<string>();
  private readonly api = inject(CoinsApi);

  protected readonly price = price;
  protected readonly sizes: { size: CandleSize; label: string }[] = [
    { size: 'OneMinute', label: '1 min' },
    { size: 'FiveMinutes', label: '5 min' },
    { size: 'FifteenMinutes', label: '15 min' },
    { size: 'OneHour', label: '1 h' },
    { size: 'FourHours', label: '4 h' },
  ];
  protected readonly size = signal<CandleSize>('FiveMinutes');
  protected readonly resource = rxResource({
    params: () => ({ address: this.address(), size: this.size() }),
    stream: ({ params }) => this.api.chart(params.address, params.size),
  });
  protected readonly chart = latestValue(this.resource, () => `${this.address()}|${this.size()}`);
  protected readonly history = computed<History>(() => {
    const candles = this.chart()?.candles ?? [];
    return {
      times: candles.map((candle) => candle.at),
      series: [{ name: 'Price', main: true, values: candles.map((candle) => candle.close) }],
    };
  });
}
