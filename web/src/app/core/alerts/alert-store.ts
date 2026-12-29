import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FLOW_STATES } from '../../shared/format/flow-state';
import { latestValue } from '../../shared/latest-value';
import { FlowApi } from '../api/flow-api';
import { Clock } from '../clock';
import { DesktopNotice } from '../desktop-notice';

const EVERY_SECONDS = 15;
const TAKE = 50;

/** The newest smart-money alerts, wherever you are in the app. */
@Injectable({ providedIn: 'root' })
export class AlertStore {
  private readonly api = inject(FlowApi);
  private readonly desktop = inject(DesktopNotice);
  private readonly tick = inject(Clock).every(EVERY_SECONDS);
  private readonly seenUntil = signal(Date.now());
  private announcedUntil = Date.now();

  readonly resource = rxResource({
    params: () => ({ tick: this.tick() }),
    stream: () => this.api.alerts(0, TAKE),
  });
  readonly alerts = latestValue(this.resource, () => 'alerts');
  readonly unseen = computed(
    () => (this.alerts()?.items ?? []).filter((a) => Date.parse(a.at) > this.seenUntil()).length,
  );

  constructor() {
    effect(() => {
      const alerts = this.alerts()?.items ?? [];
      untracked(() => {
        for (const alert of alerts.filter((a) => Date.parse(a.at) > this.announcedUntil)) {
          this.desktop.show(`${alert.symbol}: ${FLOW_STATES[alert.state].label}`, alert.reason);
        }
        this.announcedUntil = Math.max(this.announcedUntil, ...alerts.map((a) => Date.parse(a.at)));
      });
    });
  }

  markSeen(): void {
    this.seenUntil.set(Date.now());
  }
}
