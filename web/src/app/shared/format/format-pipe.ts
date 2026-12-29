import { Pipe, PipeTransform } from '@angular/core';
import { ageFromHours, change, count, price, share, times, usd } from './format';

const FORMATS = { usd, price, change, times, share, count, age: ageFromHours };

/** `{{ value | fmt: 'usd' }}` */
@Pipe({ name: 'fmt' })
export class FormatPipe implements PipeTransform {
  transform(value: number | null | undefined, format: keyof typeof FORMATS): string {
    return FORMATS[format](value);
  }
}
