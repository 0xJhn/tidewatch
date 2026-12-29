import { Pipe, PipeTransform, inject } from '@angular/core';
import { Clock } from '../../core/clock';
import { ago } from './format';

/** `{{ iso | ago }}`. Impure on purpose: it reads the clock signal, so the text keeps up. */
@Pipe({ name: 'ago', pure: false })
export class AgoPipe implements PipeTransform {
  private readonly clock = inject(Clock);

  transform(iso: string | null | undefined): string {
    return ago(iso, this.clock.now());
  }
}
