import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Page, Suspicion, TrustScore, TrustStatus } from '../models';

@Injectable({ providedIn: 'root' })
export class TrustApi {
  private readonly http = inject(HttpClient);

  list(suspicion: Suspicion, skip: number, take: number) {
    return this.http.get<Page<TrustScore>>('/api/trust', { params: { suspicion, skip, take } });
  }

  score(address: string) {
    return this.http.get<TrustScore>(`/api/trust/${encodeURIComponent(address)}`);
  }

  status() {
    return this.http.get<TrustStatus>('/api/trust/status');
  }
}
