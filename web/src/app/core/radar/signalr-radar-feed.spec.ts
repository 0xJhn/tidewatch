import { retryDelay } from './signalr-radar-feed';

it('waits longer after each failed connection, up to half a minute', () => {
  expect([0, 1, 2, 10, 500].map(retryDelay)).toEqual([1000, 2000, 4000, 30_000, 30_000]);
});
