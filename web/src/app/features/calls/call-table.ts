import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FlowApi } from '../../core/api/flow-api';
import { Clock } from '../../core/clock';
import { CallRow } from '../../core/models';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FormatPipe } from '../../shared/format/format-pipe';
import { latestValue } from '../../shared/latest-value';
import { SortHeader } from '../../shared/sort/sort-header';
import { Columns, Sorting, moment, sortRows } from '../../shared/sort/sorting';
import { CoinName } from '../../shared/ui/coin-name';
import { Delta } from '../../shared/ui/delta';
import { FlowNotice } from '../../shared/ui/flow-notice';
import { Notice } from '../../shared/ui/notice';
import { TraderName } from '../../shared/ui/trader-name';

const TAKE = 200;

const COLUMNS = {
  at: ({ call }) => moment(call.at),
  caller: ({ call }) => call.caller,
  followers: ({ call }) => call.followers,
  record: ({ record }) => record.medianPeak,
  coin: ({ call }) => call.symbol,
  marketCap: ({ call }) => call.marketCapAtCallUsd,
  peak: ({ call }) => call.peakMultiple,
  now: ({ call }) => call.changeNow,
  holding: ({ call }) => (call.hasSold ? -1 : call.holdingUsd),
} satisfies Columns<CallRow>;

@Component({
  selector: 'tw-call-table',
  imports: [AgoPipe, CoinName, Delta, FlowNotice, FormatPipe, Notice, SortHeader, TraderName],
  template: `
    @if (rows().length) {
      <div class="table-scroll">
        <table class="table">
          <thead>
            <tr>
              <th twSort="at" [sorting]="sorting">Time</th>
              <th twSort="caller" [sorting]="sorting" text>Caller</th>
              <th class="r" twSort="followers" [sorting]="sorting">Followers</th>
              <th
                class="r"
                twSort="record"
                [sorting]="sorting"
                tip="The middle of how high their recent calls went, and how many calls that is based on."
              >
                Usual peak
              </th>
              <th twSort="coin" [sorting]="sorting" text>Coin</th>
              <th scope="col">What they say</th>
              <th class="r" twSort="marketCap" [sorting]="sorting">Cap at call</th>
              <th
                class="r"
                twSort="peak"
                [sorting]="sorting"
                tip="The highest price since the call. 2.0x means it doubled at some point."
              >
                Peak
              </th>
              <th class="r" twSort="now" [sorting]="sorting" tip="Price now against the call.">
                Now
              </th>
              <th
                class="r"
                twSort="holding"
                [sorting]="sorting"
                tip="How much the caller still holds. Sold means they got out after telling others to get in."
              >
                Caller holds
              </th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows(); track row.call.id) {
              @let call = row.call;
              <tr>
                <td class="muted">{{ call.at | ago }}</td>
                <td class="caller">
                  <tw-trader-name
                    [trader]="{ wallet: call.wallet, name: call.caller, avatarUrl: call.avatarUrl }"
                  />
                </td>
                <td class="r num">{{ call.followers | fmt: 'count' }}</td>
                <td class="r num">
                  {{ row.record.medianPeak | fmt: 'times' }}
                  <span class="faint">of {{ row.record.calls }}</span>
                </td>
                <td>
                  <tw-coin-name
                    [address]="call.coinAddress"
                    [symbol]="call.symbol"
                    [logoUrl]="call.logoUrl"
                  />
                </td>
                <td class="fill muted" [title]="call.text ?? ''">{{ call.text || '–' }}</td>
                <td class="r num">{{ call.marketCapAtCallUsd | fmt: 'usd' }}</td>
                <td class="r num">{{ call.peakMultiple | fmt: 'times' }}</td>
                <td class="r"><tw-delta [value]="call.changeNow" /></td>
                <td class="r num">
                  @if (call.hasSold) {
                    <span class="sold">Sold</span>
                  } @else {
                    {{ call.holdingUsd | fmt: 'usd' }}
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else if (resource.error()) {
      <tw-notice [failure]="resource.error()" (retry)="resource.reload()" />
    } @else if (calls()) {
      <tw-flow-notice title="No calls yet">They come in within a minute.</tw-flow-notice>
    } @else {
      <tw-notice loading="Fetching calls" />
    }
  `,
  styles: `
    .table td {
      height: 40px;
    }
    .table .fill {
      min-width: 260px;
    }
    .caller {
      max-width: 180px;
    }
    .sold {
      color: var(--down);
      font-weight: 600;
    }
  `,
})
export class CallTable {
  private readonly api = inject(FlowApi);
  private readonly tick = inject(Clock).every(30);
  protected readonly sorting = new Sorting<keyof typeof COLUMNS>();
  protected readonly resource = rxResource({
    params: () => ({ tick: this.tick() }),
    stream: () => this.api.calls(TAKE),
  });
  protected readonly calls = latestValue(this.resource, () => 'calls');
  protected readonly rows = computed(() =>
    sortRows(this.calls() ?? [], COLUMNS, this.sorting.order()),
  );
}
