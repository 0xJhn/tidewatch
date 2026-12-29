import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  AlertPage,
  Brief,
  CallRow,
  FlowStatus,
  MarketSignal,
  Narrative,
  ScoreLine,
  SetupRow,
  SignalType,
  TapeRow,
  TraderProfile,
  TraderRow,
  WalletKind,
  WordWave,
} from '../models';
import { query } from './query';

/** What watched wallets do, and what people say. */
@Injectable({ providedIn: 'root' })
export class FlowApi {
  private readonly http = inject(HttpClient);

  tape(kind: WalletKind | null, take: number) {
    return this.http.get<TapeRow[]>('/api/flow/tape', { params: query({ kind, take }) });
  }

  setups(minutes: number) {
    return this.http.get<SetupRow[]>('/api/flow/setups', { params: { minutes } });
  }

  alerts(skip: number, take: number) {
    return this.http.get<AlertPage>('/api/flow/alerts', { params: { skip, take } });
  }

  scorecard() {
    return this.http.get<ScoreLine[]>('/api/flow/scorecard');
  }

  narratives() {
    return this.http.get<Narrative[]>('/api/flow/narratives');
  }

  words() {
    return this.http.get<WordWave[]>('/api/flow/words');
  }

  signals(type: SignalType | null, take: number) {
    return this.http.get<MarketSignal[]>('/api/flow/signals', { params: query({ type, take }) });
  }

  calls(take: number) {
    return this.http.get<CallRow[]>('/api/flow/calls', { params: { take } });
  }

  brief() {
    return this.http.get<Brief>('/api/flow/brief');
  }

  traders() {
    return this.http.get<TraderRow[]>('/api/traders');
  }

  trader(wallet: string) {
    return this.http.get<TraderProfile>(`/api/traders/${encodeURIComponent(wallet)}`);
  }

  status() {
    return this.http.get<FlowStatus>('/api/flow/status');
  }
}
