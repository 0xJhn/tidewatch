import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';

/** The coin or trader sheet that can lie over any page. It lives in the URL, so it can be shared. */
@Injectable({ providedIn: 'root' })
export class Panels {
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);
  readonly coin = computed(() => this.query()?.get('coin') ?? null);
  readonly trader = computed(() => this.query()?.get('trader') ?? null);

  openCoin(address: string): void {
    this.show(address, null);
  }

  openTrader(wallet: string): void {
    this.show(null, wallet);
  }

  close(): void {
    this.show(null, null);
  }

  private show(coin: string | null, trader: string | null): void {
    void this.router.navigate([], {
      queryParams: { coin, trader },
      queryParamsHandling: 'merge',
    });
  }
}
