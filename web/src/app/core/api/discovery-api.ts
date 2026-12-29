import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { DiscoveryStatus, Page, Snapshot, Token, TokenOrder } from '../models';
import { query } from './query';

@Injectable({ providedIn: 'root' })
export class DiscoveryApi {
  private readonly http = inject(HttpClient);

  tokens(search: string, order: TokenOrder | null, skip: number, take: number) {
    return this.http.get<Page<Token>>('/api/tokens', {
      params: query({
        search,
        sort: order?.key,
        descending: order ? String(order.descending) : null,
        skip,
        take,
      }),
    });
  }

  token(address: string) {
    return this.http.get<Token>(`/api/tokens/${encodeURIComponent(address)}`);
  }

  snapshots(address: string, hours: number) {
    return this.http.get<Snapshot[]>(`/api/tokens/${encodeURIComponent(address)}/snapshots`, {
      params: { hours },
    });
  }

  status() {
    return this.http.get<DiscoveryStatus>('/api/discovery/status');
  }
}
