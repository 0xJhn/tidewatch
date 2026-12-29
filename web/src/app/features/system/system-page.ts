import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Observable, catchError, forkJoin, map, of, switchMap, timer } from 'rxjs';
import { DiscoveryApi } from '../../core/api/discovery-api';
import { FlowApi } from '../../core/api/flow-api';
import { RadarApi } from '../../core/api/radar-api';
import { ThemesApi } from '../../core/api/themes-api';
import { TrustApi } from '../../core/api/trust-api';
import { RadarStore } from '../../core/radar/radar-store';
import { AgoPipe } from '../../shared/format/ago-pipe';
import { Notice } from '../../shared/ui/notice';
import { FeedTable } from './feed-table';
import {
  Answer,
  HealthState,
  judge,
  readDiscovery,
  readFlow,
  readRadar,
  readThemes,
  readTrust,
} from './health';
import { KeyGuide } from './key-guide';

const EVERY_MS = 10_000;

const STATES: Record<HealthState, { icon: string; label: string }> = {
  ok: { icon: '●', label: 'Working' },
  warning: { icon: '▲', label: 'Has an error' },
  down: { icon: '■', label: 'Down' },
};

const ask = <T>(request: Observable<T>): Observable<Answer<T>> =>
  request.pipe(
    map((value) => ({ value })),
    catchError((failure: unknown) => of({ failure })),
  );

@Component({
  selector: 'tw-system-page',
  imports: [AgoPipe, FeedTable, KeyGuide, Notice],
  templateUrl: './system-page.html',
  styleUrl: './system-page.scss',
})
export class SystemPage {
  private readonly discovery = inject(DiscoveryApi);
  private readonly flow = inject(FlowApi);
  private readonly themes = inject(ThemesApi);
  private readonly trust = inject(TrustApi);
  private readonly radar = inject(RadarApi);
  protected readonly store = inject(RadarStore);

  protected readonly states = STATES;
  protected readonly resource = rxResource({
    stream: () =>
      timer(0, EVERY_MS).pipe(
        switchMap(() =>
          forkJoin({
            discovery: ask(this.discovery.status()),
            flow: ask(this.flow.status()),
            themes: ask(this.themes.status()),
            trust: ask(this.trust.status()),
            radar: ask(this.radar.timeline()),
          }),
        ),
      ),
  });
  protected readonly services = computed(() => {
    const answers = this.resource.value();
    if (!answers) return null;
    return [
      judge(
        'Discovery',
        'Finds tokens and refreshes their prices',
        answers.discovery,
        readDiscovery,
      ),
      judge('Flow', 'Follows smart money, coins and traders', answers.flow, readFlow),
      judge('Themes', 'Sorts tokens into themes', answers.themes, readThemes),
      judge('Trust', 'Scores how likely volume is faked', answers.trust, readTrust),
      judge('Radar', 'Ranks themes and grades signals', answers.radar, readRadar),
    ];
  });
  protected readonly sources = computed(() => {
    const answer = this.resource.value()?.discovery;
    return answer && 'value' in answer ? answer.value.sources : null;
  });
  protected readonly gmgn = computed(() => {
    const answer = this.resource.value()?.flow;
    return answer && 'value' in answer ? answer.value : null;
  });
  protected readonly summary = computed(() => {
    const services = this.services() ?? [];
    const broken = services.filter((service) => service.state !== 'ok').length;
    if (broken > 0) return `${broken} of ${services.length} services need a look.`;
    const failing = (this.sources() ?? []).filter((source) => source.lastError).length;
    return failing === 0
      ? 'Everything is working.'
      : `All services work, but ${failing === 1 ? 'one data source has' : `${failing} data sources have`} an error.`;
  });
}
