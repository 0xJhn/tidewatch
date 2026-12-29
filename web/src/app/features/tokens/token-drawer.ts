import { Component, computed, inject, input, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { DiscoveryApi } from '../../core/api/discovery-api';
import { TrustApi } from '../../core/api/trust-api';
import { Snapshot } from '../../core/models';
import { RadarStore } from '../../core/radar/radar-store';
import { History, HistoryChart } from '../../shared/charts/history-chart';
import { thin } from '../../shared/charts/scale';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { FormatPipe } from '../../shared/format/format-pipe';
import { price, usd } from '../../shared/format/format';
import { webUrl } from '../../shared/format/safe-url';
import { latestValue } from '../../shared/latest-value';
import { Avatar } from '../../shared/ui/avatar';
import { Delta } from '../../shared/ui/delta';
import { Drawer } from '../../shared/ui/drawer';
import { Notice } from '../../shared/ui/notice';
import { Suspicion } from '../../shared/ui/suspicion';

type Measure = 'priceUsd' | 'volumeH1' | 'liquidityUsd';

@Component({
  selector: 'tw-token-drawer',
  imports: [AgoPipe, Avatar, Delta, Drawer, FormatPipe, HistoryChart, Notice, Suspicion],
  templateUrl: './token-drawer.html',
  styleUrl: './token-drawer.scss',
})
export class TokenDrawer {
  readonly address = input.required<string>();
  readonly closed = output<void>();
  private readonly discovery = inject(DiscoveryApi);
  private readonly trustApi = inject(TrustApi);
  protected readonly store = inject(RadarStore);

  protected readonly measures: { key: Measure; label: string }[] = [
    { key: 'priceUsd', label: 'Price' },
    { key: 'volumeH1', label: 'Volume 1 h' },
    { key: 'liquidityUsd', label: 'Liquidity' },
  ];
  protected readonly measure = signal<Measure>('priceUsd');
  private readonly request = computed(() => ({
    address: this.address(),
    tick: this.store.live()?.asOf,
  }));

  protected readonly tokenResource = rxResource({
    params: this.request,
    stream: ({ params }) => this.discovery.token(params.address),
  });
  protected readonly snapshotsResource = rxResource({
    params: this.request,
    stream: ({ params }) => this.discovery.snapshots(params.address, 24),
  });
  protected readonly trustResource = rxResource({
    params: this.request,
    stream: ({ params }) => this.trustApi.score(params.address),
  });
  protected readonly token = latestValue(this.tokenResource, this.address);
  protected readonly snapshots = latestValue(this.snapshotsResource, this.address);
  protected readonly trust = latestValue(this.trustResource, this.address);

  protected readonly link = computed(() => webUrl(this.token()?.url));
  protected readonly format = computed(() => (this.measure() === 'priceUsd' ? price : usd));
  protected readonly history = computed(() =>
    toHistory(thin(this.snapshots() ?? [], 180), this.measure()),
  );
}

function toHistory(snapshots: Snapshot[], measure: Measure): History {
  return {
    times: snapshots.map((snapshot) => snapshot.takenAt),
    series: [{ name: 'Value', main: true, values: snapshots.map((snapshot) => snapshot[measure]) }],
  };
}
