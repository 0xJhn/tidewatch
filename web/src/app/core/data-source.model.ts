import { HttpInterceptorFn } from '@angular/common/http';
import { Provider } from '@angular/core';

/** Where data comes from. Builds pick one: the real backend, or simulated data. */
export interface DataSource {
  isDemo: boolean;
  interceptors: HttpInterceptorFn[];
  providers: Provider[];
}
