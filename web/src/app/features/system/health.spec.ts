import { HttpErrorResponse } from '@angular/common/http';
import { judge, readRadar, readTrust } from './health';

const trust = { scored: 9, low: 5, medium: 3, high: 1, lastDeepCheckAt: null, lastError: null };

it('tells working, failing and silent services apart', () => {
  expect(judge('Trust', '', { value: trust }, readTrust).state).toBe('ok');
  expect(judge('Trust', '', { value: { ...trust, lastError: 'Slow' } }, readTrust)).toMatchObject({
    state: 'warning',
    error: 'Slow',
  });
  expect(
    judge('Radar', '', { failure: new HttpErrorResponse({ status: 502 }) }, readRadar),
  ).toMatchObject({ state: 'down', error: 'Answered with error 502' });
  expect(
    judge('Radar', '', { failure: new HttpErrorResponse({ status: 0 }) }, readRadar).error,
  ).toBe("Doesn't answer");
});
