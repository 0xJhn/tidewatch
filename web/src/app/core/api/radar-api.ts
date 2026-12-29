import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Page,
  RadarView,
  ReportCard,
  StageSignal,
  ThemeDetail,
  Timeline,
  VolumeSample,
} from '../models';
import { query } from './query';

@Injectable({ providedIn: 'root' })
export class RadarApi {
  private readonly http = inject(HttpClient);

  /** Without `at`, the newest view; with it, the last recorded view at or before that time. */
  view(at?: string) {
    return this.http.get<RadarView>('/api/radar', { params: query({ at }) });
  }

  timeline() {
    return this.http.get<Timeline>('/api/radar/timeline');
  }

  volume(from: string, to: string) {
    return this.http.get<VolumeSample[]>('/api/radar/volume', { params: { from, to } });
  }

  theme(slug: string, at: string | null, hours: number) {
    return this.http.get<ThemeDetail>(`/api/radar/themes/${encodeURIComponent(slug)}`, {
      params: query({ at, hours }),
    });
  }

  signals(skip: number, take: number) {
    return this.http.get<Page<StageSignal>>('/api/radar/signals', { params: { skip, take } });
  }

  reportCard() {
    return this.http.get<ReportCard>('/api/radar/report-card');
  }
}
