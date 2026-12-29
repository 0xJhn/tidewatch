import { DataSource } from './data-source.model';
import { RadarFeed } from './radar/radar-feed';
import { SignalrRadarFeed } from './radar/signalr-radar-feed';

/** The real backend. The `mock` build configuration swaps this file for simulated data. */
export const dataSource: DataSource = {
  isDemo: false,
  interceptors: [],
  providers: [{ provide: RadarFeed, useClass: SignalrRadarFeed }],
};
