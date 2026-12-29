import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpParams,
  HttpRequest,
  HttpResponse,
} from '@angular/common/http';
import { delay, of, throwError, timer, switchMap } from 'rxjs';
import { DemoCatalog } from './demo-catalog';
import * as flow from './demo-flow';
import { DEMO_TOKENS, DemoToken, snapshotAt } from './demo-market';
import { RECORDED_SINCE, detailAt, reportCardAt, signalsUntil, viewAt } from './demo-radar';
import { seeded } from './random';

const HOUR = 3_600_000;
const LATENCY_MS = 90;
const NOT_FOUND = Symbol('not found');

interface Call {
  id: string;
  params: HttpParams;
  body: Record<string, never>;
}

const catalog = new DemoCatalog();
const minutesAgo = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString();

function page<T>(items: T[], params: HttpParams) {
  const skip = Number(params.get('skip') ?? 0);
  const take = Number(params.get('take') ?? 50);
  return { items: items.slice(skip, skip + take), total: items.length };
}

const moment = (params: HttpParams) => {
  const at = params.get('at');
  return at ? Math.min(Date.now(), Math.max(RECORDED_SINCE, Date.parse(at))) : Date.now();
};

const toToken = (token: DemoToken) => ({
  address: token.address,
  name: token.name,
  symbol: token.symbol,
  description: `${token.name} is a made-up coin for the demo.`,
  imageUrl: null,
  url: `https://dexscreener.com/solana/${token.address}`,
  themeHint: null,
  pairCreatedAt: new Date(token.bornAt).toISOString(),
  firstSeenAt: new Date(token.bornAt + 600_000).toISOString(),
  lastSeenAt: new Date().toISOString(),
  latest: snapshotAt(token, Date.now()),
});

type TokenView = ReturnType<typeof toToken>;

const SORTS: Record<string, (token: TokenView) => string | number> = {
  Name: (t) => t.symbol.toUpperCase(),
  Price: (t) => t.latest.priceUsd,
  ChangeH1: (t) => t.latest.priceChangeH1 ?? 0,
  ChangeH24: (t) => t.latest.priceChangeH24 ?? 0,
  VolumeH1: (t) => t.latest.volumeH1,
  VolumeH24: (t) => t.latest.volumeH24,
  Trades: (t) => t.latest.buysH1 + t.latest.sellsH1,
  Liquidity: (t) => t.latest.liquidityUsd ?? 0,
  MarketCap: (t) => t.latest.marketCapUsd ?? 0,
  Age: (t) => -Date.parse(t.pairCreatedAt),
};

const toScore = (token: DemoToken) => ({
  tokenAddress: token.address,
  suspicion: token.suspicion,
  trustedShare: { Low: 1, Medium: 0.5, High: 0 }[token.suspicion],
  flags: token.flags,
  uniqueTradersH1:
    seeded(`traders-${token.symbol}`) < 0.5 ? null : Math.round(seeded(token.symbol) * 900 + 40),
  deepCheckedAt: token.suspicion === 'Low' ? null : minutesAgo(18),
  scoredAt: minutesAgo(1),
});

const find = (address: string) => DEMO_TOKENS.find((token) => token.address === address);

const ROUTES: [string, RegExp, (call: Call) => unknown][] = [
  ['GET', /^\/api\/radar$/, ({ params }) => viewAt(moment(params), !params.has('at'))],
  [
    'GET',
    /^\/api\/radar\/timeline$/,
    () => ({
      from: new Date(RECORDED_SINCE).toISOString(),
      to: new Date().toISOString(),
      points: 2160,
    }),
  ],
  [
    'GET',
    /^\/api\/radar\/volume$/,
    ({ params }) => {
      const time = (name: string) => Date.parse(params.get(name) ?? '');
      const [from, to] = [time('from'), time('to')] as const;
      return Array.from({ length: 48 }, (_, i) => viewAt(from + ((to - from) * i) / 47, false)).map(
        ({ asOf, rawVolumeH1, trustedVolumeH1 }) => ({ at: asOf, rawVolumeH1, trustedVolumeH1 }),
      );
    },
  ],
  [
    'GET',
    /^\/api\/radar\/themes\/([^/]+)$/,
    ({ id, params }) =>
      detailAt(id, moment(params), Number(params.get('hours') ?? 24)) ?? NOT_FOUND,
  ],
  ['GET', /^\/api\/radar\/signals$/, ({ params }) => page(signalsUntil(Date.now()), params)],
  ['GET', /^\/api\/radar\/report-card$/, () => reportCardAt(Date.now())],
  [
    'GET',
    /^\/api\/tokens$/,
    ({ params }) => {
      const search = (params.get('search') ?? '').toLowerCase();
      const matches = DEMO_TOKENS.filter((t) =>
        `${t.name} ${t.symbol} ${t.address}`.toLowerCase().includes(search),
      );
      const read = SORTS[params.get('sort') ?? 'VolumeH24'] ?? SORTS['VolumeH24']!;
      const direction = params.get('descending') === 'false' ? 1 : -1;
      const byChoice = (a: TokenView, b: TokenView) => (read(a) > read(b) ? 1 : -1) * direction;
      return page(matches.map(toToken).sort(byChoice), params);
    },
  ],
  [
    'GET',
    /^\/api\/tokens\/([^/]+)$/,
    ({ id }) => {
      const token = find(id);
      return token ? toToken(token) : NOT_FOUND;
    },
  ],
  [
    'GET',
    /^\/api\/tokens\/([^/]+)\/snapshots$/,
    ({ id, params }) => {
      const token = find(id);
      const span = Number(params.get('hours') ?? 24) * HOUR;
      const now = Date.now();
      return token
        ? Array.from({ length: 145 }, (_, i) => snapshotAt(token, now - span + (span * i) / 144))
        : NOT_FOUND;
    },
  ],
  [
    'GET',
    /^\/api\/discovery\/status$/,
    () => ({
      trackedTokens: DEMO_TOKENS.length,
      lastRefreshAt: minutesAgo(0.4),
      lastError: null,
      sources: [
        { name: 'DEX Screener boosts', lastRunAt: minutesAgo(1), lastFound: 6, lastError: null },
        { name: 'DEX Screener profiles', lastRunAt: minutesAgo(1), lastFound: 11, lastError: null },
        {
          name: 'GeckoTerminal new pools',
          lastRunAt: minutesAgo(9),
          lastFound: 0,
          lastError: 'Rate limited, trying again in 2 minutes',
        },
      ],
    }),
  ],
  [
    'GET',
    /^\/api\/trust$/,
    ({ params }) =>
      page(DEMO_TOKENS.filter((t) => t.suspicion === params.get('suspicion')).map(toScore), params),
  ],
  [
    'GET',
    /^\/api\/trust\/status$/,
    () => {
      const count = (level: string) =>
        DEMO_TOKENS.filter((token) => token.suspicion === level).length;
      return {
        scored: DEMO_TOKENS.length,
        low: count('Low'),
        medium: count('Medium'),
        high: count('High'),
        lastDeepCheckAt: minutesAgo(3),
        lastError: null,
      };
    },
  ],
  [
    'GET',
    /^\/api\/trust\/([^/]+)$/,
    ({ id }) => {
      const token = find(id);
      return token ? toScore(token) : NOT_FOUND;
    },
  ],
  ['GET', /^\/api\/themes$/, () => catalog.list()],
  ['POST', /^\/api\/themes$/, ({ body }) => catalog.create(body['slug']!, body as never)],
  ['GET', /^\/api\/themes\/status$/, () => catalog.status()],
  ['GET', /^\/api\/themes\/([^/]+)\/tokens$/, ({ id, params }) => page(catalog.tokens(id), params)],
  [
    'PUT',
    /^\/api\/themes\/([^/]+)$/,
    ({ id, body }) => (catalog.has(id) ? catalog.update(id, body as never) : NOT_FOUND),
  ],
  ['DELETE', /^\/api\/themes\/([^/]+)$/, ({ id }) => catalog.remove(id)],
  [
    'PUT',
    /^\/api\/assignments\/([^/]+)$/,
    ({ id, body }) => catalog.assign(id, body['themeSlug']!),
  ],
  ['GET', /^\/api\/theme-suggestions$/, () => catalog.suggestions()],
  [
    'POST',
    /^\/api\/theme-suggestions\/([^/]+)\/accept$/,
    ({ id, body }) => catalog.accept(id, body['name']!, body['icon']!),
  ],
];

/** Looks a coin up and answers 404 when the demo doesn't have it. */
const withCoin = (read: (token: DemoToken, params: HttpParams) => unknown) => (call: Call) => {
  const token = find(call.id);
  return token ? read(token, call.params) : NOT_FOUND;
};

ROUTES.push(
  ['GET', /^\/api\/flow\/status$/, flow.flowStatus],
  ['GET', /^\/api\/flow\/tape$/, ({ params }) => flow.tapeOf(params.get('kind')).slice(0, 60)],
  ['GET', /^\/api\/flow\/setups$/, flow.setups],
  ['GET', /^\/api\/flow\/alerts$/, ({ params }) => page(flow.DEMO_ALERTS, params)],
  ['GET', /^\/api\/flow\/scorecard$/, flow.scorecard],
  ['GET', /^\/api\/flow\/narratives$/, flow.narratives],
  ['GET', /^\/api\/flow\/words$/, flow.words],
  ['GET', /^\/api\/flow\/signals$/, ({ params }) => flow.marketSignals(params.get('type'))],
  ['GET', /^\/api\/flow\/calls$/, flow.calls],
  ['GET', /^\/api\/flow\/brief$/, flow.brief],
  ['GET', /^\/api\/traders$/, flow.traderRows],
  ['GET', /^\/api\/traders\/([^/]+)$/, ({ id }) => flow.traderOf(id) ?? NOT_FOUND],
  ['GET', /^\/api\/coins$/, ({ params }) => flow.boardOf(params.get('list') ?? '1h')],
  [
    'GET',
    /^\/api\/launches$/,
    ({ params }) => flow.launchesOf((params.get('stage') ?? 'new') as 'new'),
  ],
  ['GET', /^\/api\/coins\/([^/]+)$/, withCoin(flow.dossierOf)],
  [
    'GET',
    /^\/api\/coins\/([^/]+)\/chart$/,
    withCoin((token, params) => flow.chartOf(token, params.get('size') ?? '')),
  ],
  [
    'GET',
    /^\/api\/coins\/([^/]+)\/wallets$/,
    withCoin((token, params) => flow.walletsOf(token, params.get('group') ?? '')),
  ],
  ['GET', /^\/api\/creators\/([^/]+)$/, ({ id }) => flow.creatorOf(id)],
  [
    'GET',
    /^\/api\/watchlist$/,
    ({ params }) =>
      (params.getAll('address') ?? []).flatMap((a) => find(a) ?? []).map((t) => flow.cardOf(t)),
  ],
);

function answer(request: HttpRequest<unknown>): unknown {
  for (const [method, path, handle] of ROUTES) {
    const match = method === request.method ? path.exec(request.url) : null;
    if (match) {
      return handle({
        id: decodeURIComponent(match[1] ?? ''),
        params: request.params,
        body: (request.body ?? {}) as Record<string, never>,
      });
    }
  }
  return NOT_FOUND;
}

export const mockBackend: HttpInterceptorFn = (request) => {
  const body = answer(request);
  if (body === NOT_FOUND) {
    const failure = new HttpErrorResponse({
      status: 404,
      statusText: 'Not Found',
      url: request.url,
    });
    return timer(LATENCY_MS).pipe(switchMap(() => throwError(() => failure)));
  }
  return of(new HttpResponse({ status: 200, body })).pipe(delay(LATENCY_MS));
};
