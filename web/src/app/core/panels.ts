import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';

const CLOSED = { coin: null, trader: null, token: null };

/** The sheet that can lie over any page. It lives in the URL, so it can be shared. */
@Injectable({ providedIn: 'root' })
export class Panels {
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);
  readonly coin = computed(() => this.query()?.get('coin') ?? null);
  readonly trader = computed(() => this.query()?.get('trader') ?? null);
  readonly token = computed(() => this.query()?.get('token') ?? null);
  readonly isOpen = computed(() => !!(this.coin() || this.trader() || this.token()));

  openCoin(address: string): void {
    this.show({ ...CLOSED, coin: address });
  }

  openTrader(wallet: string): void {
    this.show({ ...CLOSED, trader: wallet });
  }

  openToken(address: string): void {
    this.show({ ...CLOSED, token: address });
  }

  close(): void {
    this.show(CLOSED);
  }

  private show(queryParams: Record<keyof typeof CLOSED, string | null>): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }
}
