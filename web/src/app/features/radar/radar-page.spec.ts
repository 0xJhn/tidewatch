import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FakeFeed, aView } from '../../../testing/fakes';
import { RadarFeed } from '../../core/radar/radar-feed';
import { RadarStore } from '../../core/radar/radar-store';
import { RadarPage } from './radar-page';

const NOW = '2026-12-29T12:00:00.000Z';

describe('RadarPage', () => {
  function setup() {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: RadarFeed, useValue: new FakeFeed() },
      ],
    });
    const store = TestBed.inject(RadarStore);
    const fixture = TestBed.createComponent(RadarPage);
    store.start();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    return { store, fixture, element, http: TestBed.inject(HttpTestingController) };
  }

  it('waits, then says so when nothing is on the radar yet', () => {
    const { fixture, element, http } = setup();
    expect(element.textContent).toContain('Reading the water');
    http.expectOne('/api/radar').flush(aView(NOW, { themes: [] }));
    fixture.detectChanges();
    expect(element.textContent).toContain('No themes to rank yet');
  });

  it('explains an unreachable backend', () => {
    const { fixture, element, http } = setup();
    http.expectOne('/api/radar').error(new ProgressEvent('offline'));
    fixture.detectChanges();
    expect(element.textContent).toContain("Can't reach TideWatch");
  });

  it('looks different when rewound, and offers the way back', () => {
    const { store, fixture, element, http } = setup();
    http.expectOne('/api/radar').flush(aView(NOW));
    http
      .expectOne('/api/radar/timeline')
      .flush({ from: '2026-12-29T06:00:00.000Z', to: NOW, points: 360 });
    fixture.detectChanges();
    expect(document.documentElement.hasAttribute('data-rewound')).toBe(false);

    store.rewind('2026-12-29T08:00:00.000Z');
    fixture.detectChanges();
    expect(document.documentElement.hasAttribute('data-rewound')).toBe(true);
    expect(element.querySelector('tw-status-strip')?.textContent).toContain('Rewound');

    const back = [...element.querySelectorAll('button')].find((b) =>
      b.textContent.includes('Back to live'),
    );
    back!.click();
    fixture.detectChanges();
    expect(store.isRewound()).toBe(false);

    fixture.destroy();
    expect(document.documentElement.hasAttribute('data-rewound')).toBe(false);
  });
});
