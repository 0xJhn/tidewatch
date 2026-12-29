import { DataSource } from '../app/core/data-source.model';
import { RadarFeed } from '../app/core/radar/radar-feed';
import { mockBackend } from './mock-backend';
import { MockRadarFeed } from './mock-radar-feed';

export const dataSource: DataSource = {
  isDemo: true,
  interceptors: [mockBackend],
  providers: [{ provide: RadarFeed, useClass: MockRadarFeed }],
};
