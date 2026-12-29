import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FakeFeed, aSignal, aView } from '../../../testing/fakes';
import { RadarFeed } from './radar-feed';
import { POLL_MS, REWIND_DEBOUNCE_MS, RadarStore } from './radar-store';

const T1 = '2026-12-29T12:01:00.000Z';
const T2 = '2026-12-29T12:02:00.000Z';
const T3 = '2026-12-29T12:03:00.000Z';
const PAST = '2026-12-29T09:00:00.000Z';

describe('RadarStore', () => {
  let feed: FakeFeed;
  let http: HttpTestingController;
  let store: RadarStore;

  beforeEach(() => {
    vi.useFakeTimers();
    feed = new FakeFeed();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RadarFeed, useValue: feed },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    store = TestBed.inject(RadarStore);
    store.start();
    http.expectOne('/api/radar/timeline').flush({ from: PAST, to: T1, points: 9 });
  });

  afterEach(() => {
    TestBed.resetTestingModule();
    vi.useRealTimers();
  });

  const answer = (asOf: string) => http.expectOne('/api/radar').flush(aView(asOf));
  const rewindTo = (at: string) => {
    store.rewind(at);
    vi.advanceTimersByTime(REWIND_DEBOUNCE_MS);
  };
  const recorded = (at: string) => http.expectOne(`/api/radar?at=${at}`);

  it('shows the first view, then what the hub pushes', () => {
    answer(T1);
    expect(store.view()?.asOf).toBe(T1);

    feed.radarUpdated$.next(aView(T2));
    expect(store.view()?.asOf).toBe(T2);
    expect(store.timeline()).toEqual({ from: PAST, to: T2 });
  });

  it('ignores a view older than the one on screen', () => {
    answer(T2);
    feed.radarUpdated$.next(aView(T1));
    expect(store.view()?.asOf).toBe(T2);
  });

  it('holds the recorded view while live updates keep coming in, then goes back', () => {
    answer(T1);
    rewindTo(PAST);
    recorded(PAST).flush(aView(PAST, { isLive: false }));
    feed.radarUpdated$.next(aView(T3));

    expect(store.isRewound()).toBe(true);
    expect(store.view()?.asOf).toBe(PAST);

    store.backToLive();
    expect(store.isRewound()).toBe(false);
    expect(store.view()?.asOf).toBe(T3);
  });

  it('asks once for a dragged scrubber', () => {
    answer(T1);
    store.rewind('2026-12-29T10:00:00.000Z');
    store.rewind('2026-12-29T09:30:00.000Z');
    rewindTo(PAST);
    recorded(PAST).flush(aView(PAST));
    http.verify();
  });

  it('drops a recorded view that arrives after going back to live', () => {
    answer(T1);
    rewindTo(PAST);
    const late = recorded(PAST);
    store.backToLive();
    vi.advanceTimersByTime(0);
    expect(late.cancelled).toBe(true);
    expect(store.view()?.asOf).toBe(T1);
  });

  it('never passes live data off as recorded when a rewind fails', () => {
    answer(T1);
    rewindTo(PAST);
    recorded(PAST).flush(null, { status: 503, statusText: 'Down' });
    expect(store.view()).toBeNull();
    expect(store.error()).not.toBeNull();
  });

  it('polls while the hub is away, and stops when it is back', () => {
    answer(T1);
    feed.status.set('reconnecting');
    TestBed.tick();
    vi.advanceTimersByTime(POLL_MS);
    answer(T2);
    expect(store.view()?.asOf).toBe(T2);

    feed.status.set('live');
    TestBed.tick();
    answer(T3); // Catches up on whatever was pushed in between.
    vi.advanceTimersByTime(POLL_MS * 2);
    http.expectNone('/api/radar');
  });

  it('keeps the last view when a refresh fails, and clears the error on the next one', () => {
    answer(T1);
    vi.advanceTimersByTime(POLL_MS);
    http.expectOne('/api/radar').error(new ProgressEvent('offline'));
    expect(store.view()?.asOf).toBe(T1);
    expect(store.error()).not.toBeNull();

    feed.radarUpdated$.next(aView(T2));
    expect(store.error()).toBeNull();
  });

  it('counts signals until they are seen', () => {
    feed.signalRaised$.next(aSignal());
    feed.signalRaised$.next(aSignal({ id: '2' }));
    expect(store.unseenSignals()).toBe(2);
    store.markSignalsSeen();
    expect(store.unseenSignals()).toBe(0);
  });
});
