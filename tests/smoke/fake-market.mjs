// Stands in for GMGN, DEX Screener, GeckoTerminal and RugCheck, so the end-to-end test never depends on them.
import { createServer } from 'node:http';

const day = 86_400_000;
const token = (n, theme, name, volumeH1, change, traders) => ({
  address: `Token${theme}${n}`.padEnd(40, '1'), pool: `Pool${theme}${n}`.padEnd(40, '1'),
  theme, name, volumeH1, change, traders,
});

// AI: broad and real. Frogs: one coin with few wallets trading in circles.
export const tokens = [
  ...[1, 2, 3, 4, 5].map((n) => token(n, 'ai', `Agent Neural ${n}`, 30_000, 5 + n, 400)),
  token(1, 'frogs', 'Frog King', 200_000, 0.1, 40),
  token(2, 'frogs', 'Pepe Pond', 900, -4, 30),
  token(3, 'frogs', 'Toad', 800, -6, 30),
];

// Smart money buys this one before DEX Screener's lists show it, so it can only arrive through the flow service.
const early = token(6, 'ai', 'Agent Neural Early', 30_000, 40, 400);
const listed = [...tokens];
tokens.push(early);

const pair = (t) => ({
  chainId: 'solana', dexId: 'raydium', url: `https://dexscreener.com/solana/${t.pool}`, pairAddress: t.pool,
  baseToken: { address: t.address, name: t.name, symbol: t.name.slice(0, 4).toUpperCase() },
  quoteToken: { address: 'So11111111111111111111111111111111111111112', name: 'SOL', symbol: 'SOL' },
  priceUsd: '0.01', txns: { h1: { buys: 400, sells: 400 } },
  volume: { h1: t.volumeH1, h24: t.volumeH1 + 23 * 10_000 },
  priceChange: { h1: t.change, h24: t.change }, liquidity: { usd: t.theme === 'frogs' ? 20_000 : 300_000 },
  marketCap: 1_000_000, pairCreatedAt: Date.now() - 5 * day,
});

const gecko = (t) => ({
  id: `solana_${t.pool}`, type: 'pool',
  attributes: {
    address: t.pool, name: t.name, volume_usd: { h1: `${t.volumeH1}` }, reserve_in_usd: '20000',
    transactions: { h1: { buys: 400, sells: 400, buyers: t.traders / 2, sellers: t.traders / 2, unique_traders: t.traders } },
  },
});

// The first token only shows up here, so losing this source would fail the test.
const trending = (t) => ({
  ...gecko(t), relationships: { base_token: { data: { id: `solana_${t.address}`, type: 'token' } } },
});

const wallet = (n) => `Trader${n}`.padEnd(40, '1');
const gmgnCoin = (t) => ({
  address: t.address, name: t.name, symbol: t.name.slice(0, 4), price: '0.01', market_cap: 1_000_000, liquidity: '300000', volume: t.volumeH1,
  price_change_percent1h: t.change, top_10_holder_rate: 0.1, is_wash_trading: t.theme === 'frogs', renounced_mint: 1, renounced_freeze_account: 1, bundler_rate: 0.01,
});
const buy = (n) => ({
  transaction_hash: `tx${n}`, maker: wallet(n), side: 'buy', amount_usd: 500, price_usd: 0.01, timestamp: Math.floor(Date.now() / 1000) - 60 * n,
  base_address: early.address, base_token: { symbol: 'EARLY', total_supply: '1000000000', launchpad: 'pump' }, maker_info: { twitter_name: `Trader ${n}`, tags: ['smart_degen'] },
});

// GMGN refuses a request without the key, the time or an id of its own. So does this one.
const gmgn = (answer) => (_, request, query) =>
  request.headers['x-apikey'] === 'smoke-test-key' && query.has('timestamp') && query.has('client_id')
    ? { code: 0, data: answer() }
    : { code: 401, error: 'AUTH_INVALID' };

const chosen = (list) => decodeURIComponent(list).split(',');
const routes = [
  [/^\/v1\/market\/rank$/, gmgn(() => ({ data: { rank: listed.map(gmgnCoin) } }))],
  [/^\/v1\/market\/hot_searches$/, gmgn(() => [{ tokens: listed.slice(0, 1).map(gmgnCoin) }])],
  [/^\/v1\/trenches$/, gmgn(() => ({ new_creation: [], near_completion: [], completed: [] }))],
  [/^\/v1\/market\/token_signal$/, gmgn(() => [])],
  [/^\/v1\/callout\/global$/, gmgn(() => ({ list: [] }))],
  [/^\/v1\/user\/smartmoney$/, gmgn(() => ({ list: [1, 2, 3].map(buy) }))],
  [/^\/v1\/user\/kol$/, gmgn(() => ({ list: [] }))],
  [/^\/v1\/user\/wallet_stats$/, gmgn(() => ({ buy: 9, sell: 5, realized_profit: '1200', pnl_stat: { winrate: 0.6, token_num: 30, avg_holding_period: 900 } }))],
  [/^\/token-profiles\/latest\/v1$/, () => listed.slice(1).map((t) => ({ url: 'https://dexscreener.com', chainId: 'solana', tokenAddress: t.address, description: null, links: null }))],
  [/^\/metas\/trending\/v1$/, () => []],
  [/^\/tokens\/v1\/solana\/(.+)$/, ([, list]) => tokens.filter((t) => chosen(list).includes(t.address)).map(pair)],
  [/^\/networks\/solana\/trending_pools$/, () => ({ data: tokens.slice(0, 1).map(trending) })],
  [/^\/networks\/solana\/pools\/multi\/(.+)$/, ([, list]) => ({ data: tokens.filter((t) => chosen(list).includes(t.pool)).map(gecko) })],
  [/^\/v1\/tokens\/([^/]+)\/report$/, () => ({ graphInsidersDetected: 0, insiderNetworks: null, totalHolders: 500, risks: [] })],
];

export const startFakeMarket = () => new Promise((resolve) => {
  const server = createServer((request, response) => {
    const { pathname: path, searchParams } = new URL(request.url, 'http://localhost');
    for (const [pattern, answer] of routes) {
      const match = path.match(pattern);
      if (match) {
        response.setHeader('content-type', 'application/json');
        return response.end(JSON.stringify(answer(match, request, searchParams)));
      }
    }
    response.statusCode = 404;
    response.end();
  });
  server.listen(0, '127.0.0.1', () => resolve({ url: `http://127.0.0.1:${server.address().port}`, close: () => server.close() }));
});
