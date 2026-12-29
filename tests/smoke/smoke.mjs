// End-to-end check: starts every service against a fake market and waits for a sensible radar.
//   node tests/smoke/smoke.mjs            in-memory data, direct sockets
//   node tests/smoke/smoke.mjs --containers   needs PostgreSQL and RabbitMQ, see .github/workflows/ci.yml
// Build first: dotnet build
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { setTimeout as sleep } from 'node:timers/promises';
import { startFakeMarket } from './fake-market.mjs';

const containers = process.argv.includes('--containers');
const configuration = process.env.CONFIGURATION ?? 'Debug';
const gateway = 'http://localhost:5100';
const market = await startFakeMarket();
const services = [];

const start = (name) => {
  const service = name.toLowerCase();
  const usesData = !['gateway', 'assistant'].includes(service);
  const child = spawn('dotnet', [`bin/${configuration}/net10.0/TideWatch.${name}.dll`], {
    cwd: new URL(`../../src/TideWatch.${name}/`, import.meta.url),
    env: {
      ...process.env,
      DexScreener__BaseUrl: market.url, GeckoTerminal__BaseUrl: market.url, RugCheck__BaseUrl: market.url,
      Gmgn__BaseUrl: market.url, Gmgn__ApiKey: 'smoke-test-key', Flow__IntervalScale: '0.1',
      Discovery__RefreshInterval: '00:00:10', Trust__DeepCheckInterval: '00:00:05', Radar__SnapshotInterval: '00:00:02',
      ...(containers && usesData ? {
        Database__Provider: 'Postgres', Messaging__Transport: 'RabbitMq',
        ConnectionStrings__database: `Host=localhost;Username=postgres;Password=${process.env.POSTGRES_PASSWORD};Database=${service}`,
        ConnectionStrings__rabbitmq: 'amqp://guest:guest@localhost:5672',
      } : {}),
    },
  });
  const running = { service, child, log: '' };
  for (const stream of [child.stdout, child.stderr]) stream.on('data', (d) => (running.log += d));
  services.push(running);
};

// A crash on Linux ends in a signal and leaves no exit code.
const hasStopped = (child) => child.exitCode !== null || child.signalCode !== null;

const get = async (path) => {
  const response = await fetch(gateway + path);
  assert.ok(response.ok, `${path} answered ${response.status}`);
  return response.json();
};

const eventually = async (what, check, seconds = 60) => {
  const deadline = Date.now() + seconds * 1000;
  for (;;) {
    try {
      const result = await check();
      console.log(`ok   ${what}`);
      return result;
    } catch (error) {
      const crashed = services.find(({ child }) => hasStopped(child));
      if (crashed) throw new Error(`${crashed.service} stopped`);
      if (Date.now() > deadline) throw new Error(`${what}: ${error.message}`);
      await sleep(1000);
    }
  }
};

try {
  ['Radar', 'Trust', 'Themes', 'Gateway', 'Assistant', 'Flow', 'Discovery'].forEach(start);

  await eventually('smart money raises an alert', async () => {
    const { items } = await get('/api/flow/alerts');
    assert.deepEqual(items.map((a) => [a.state, a.symbol]), [['Cluster', 'EARLY']]);
  });
  await eventually('discovery tracks every token, also the one only smart money knew', async () =>
    assert.equal((await get('/api/tokens')).total, 9));
  await eventually('themes sorts them', async () => {
    assert.equal((await get('/api/themes/ai')).tokenCount, 6);
    assert.equal((await get('/api/themes/frogs')).tokenCount, 3);
  });
  await eventually('the theme comes back to say where smart money goes', async () => {
    const [first] = await get('/api/flow/narratives');
    assert.deepEqual([first.slug, first.mood, first.buyers], ['ai', 'MoneyIn', 3]);
  });
  await eventually('traders are measured', async () => {
    const traders = await get('/api/traders');
    assert.ok(traders.every((t) => t.stats?.profitUsd === 1200));
    assert.equal(traders[0].early, 1);
  });
  await eventually('trust sees through circular trading', async () => {
    const frog = (await get('/api/trust?take=200')).items.find((s) => s.tokenAddress.startsWith('Tokenfrogs1'));
    assert.notEqual(frog.suspicion, 'Low');
    assert.equal(frog.uniqueTradersH1, 40);
    assert.ok(frog.flags.some((f) => f.code === 'wash-trading'));
  });
  await eventually('radar ranks the real theme above the faked one', async () => {
    const { themes } = await get('/api/radar');
    const [ai, frogs] = ['ai', 'frogs'].map((slug) => themes.find((t) => t.slug === slug));
    assert.equal(ai.stage, 'Heating');
    assert.equal(ai.trustedVolumeH1, ai.rawVolumeH1);
    assert.notEqual(frogs.stage, 'Heating');
    assert.ok(frogs.trustedVolumeH1 < frogs.rawVolumeH1);
    assert.ok(themes.indexOf(ai) < themes.indexOf(frogs));
  });
  await eventually('history can be rewound', async () => {
    const { from, points } = await get('/api/radar/timeline');
    assert.ok(points > 1);
    assert.equal((await get(`/api/radar?at=${encodeURIComponent(from)}`)).isLive, false);
  });
  await eventually('the assistant is up', async () => assert.ok((await fetch('http://localhost:5105/health')).ok));
  console.log('PASS');
} catch (error) {
  console.error(`FAIL ${error.message}`);
  // The gateway only repeats that the others are unreachable.
  for (const { service, child, log } of services.filter((s) => s.service !== 'gateway')) {
    const lines = log.split('\n').filter((line) => !/^\s+at (System|Microsoft|Npgsql)\./.test(line));
    console.error(`--- ${service} ${hasStopped(child) ? 'STOPPED' : 'running'} ---\n${lines.slice(-40).join('\n')}`);
  }
  process.exitCode = 1;
} finally {
  services.forEach(({ child }) => child.kill());
  market.close();
}
