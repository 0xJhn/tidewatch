import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { aView } from '../../../testing/fakes';
import { RadarView } from '../models';
import { RadarStore } from './radar-store';
import { TideHistory } from './tide-history';

const T1 = '2026-12-29T12:01:00.000Z';
const T2 = '2026-12-29T12:02:00.000Z';
const T3 = '2026-12-29T12:03:00.000Z';

it('joins recorded history and live updates into one line', () => {
  const live = signal<RadarView | null>(aView(T3));
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: RadarStore, useValue: { live } },
    ],
  });
  const history = TestBed.inject(TideHistory);
  TestBed.tick();

  history.load(Date.parse(T1), Date.parse(T3));
  TestBed.inject(HttpTestingController)
    .expectOne(`/api/radar/volume?from=${T1}&to=${T3}`)
    .flush([T2, T1, T3].map((at) => ({ at, rawVolumeH1: 10, trustedVolumeH1: 8 })));

  expect(history.points().map((point) => point.at)).toEqual(
    [T1, T2, T3].map((at) => Date.parse(at)),
  );
  expect(history.points()[0]).toEqual({ at: Date.parse(T1), raw: 10, trusted: 8 });
});
