import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  CandleSize,
  CoinBoard,
  CoinCard,
  CoinChart,
  CoinDossier,
  CoinList,
  CoinWallet,
  CreatorRecord,
  LaunchStage,
  WalletGroup,
} from '../models';

@Injectable({ providedIn: 'root' })
export class CoinsApi {
  private readonly http = inject(HttpClient);

  board(list: CoinList) {
    return this.http.get<CoinBoard>('/api/coins', { params: { list } });
  }

  launches(stage: LaunchStage) {
    return this.http.get<CoinBoard>('/api/launches', { params: { stage } });
  }

  watched(address: string[]) {
    return this.http.get<CoinCard[]>('/api/watchlist', { params: { address } });
  }

  coin(address: string) {
    return this.http.get<CoinDossier>(this.path(address));
  }

  chart(address: string, size: CandleSize) {
    return this.http.get<CoinChart>(`${this.path(address)}/chart`, { params: { size } });
  }

  wallets(address: string, group: WalletGroup) {
    return this.http.get<CoinWallet[]>(`${this.path(address)}/wallets`, { params: { group } });
  }

  creator(wallet: string) {
    return this.http.get<CreatorRecord>(`/api/creators/${encodeURIComponent(wallet)}`);
  }

  private path(address: string): string {
    return `/api/coins/${encodeURIComponent(address)}`;
  }
}
