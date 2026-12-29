// Stores your GMGN key where only your Windows account can read it, outside this repository.
//
//   node tools/gmgn-key.mjs           create a key on gmgn.ai, paste it here, test it, store it
//   node tools/gmgn-key.mjs --remove  forget the stored key
//
// The key is never shown, never written to the project and only ever sent to openapi.gmgn.ai.
import { spawnSync } from 'node:child_process';
import { generateKeyPairSync, randomUUID } from 'node:crypto';
import { request } from 'node:https';

const SECRETS = ['--id', 'tidewatch-flow'];

if (process.argv.includes('--remove')) {
  secrets(['remove', 'Gmgn:ApiKey', ...SECRETS]);
  console.log('The key is forgotten here. Delete it on gmgn.ai as well if you no longer need it.');
} else {
  await setUp();
}

async function setUp() {
  if (!process.stdin.isTTY) {
    stop('Run this in a terminal window, so the key can be typed without being shown.');
  }

  console.log(`
1. Open this link and sign in to GMGN if it asks:

   ${keyPage()}

2. Create the key. Leave trading (swap) permissions off: TideWatch only reads.
3. Copy the key and paste it below. Nothing will appear while you paste. That is on purpose.
`);
  const key = (await readHidden('GMGN key: ')).trim();
  if (!/^[\w-]{8,200}$/.test(key)) {
    stop("That doesn't look like a key. Nothing was stored.");
  }

  const problem = await test(key);
  if (problem) {
    stop(`${problem} Nothing was stored.`);
  }

  secrets(['set', ...SECRETS], JSON.stringify({ 'Gmgn:ApiKey': key }));
  console.log('The key works and is stored. Restart TideWatch to use it.');
}

/**
 * GMGN wants a public key when it makes an API key, for requests that trade. TideWatch never makes those,
 * so the private half is thrown away here: with it gone, nobody can ever trade with this API key.
 */
function keyPage() {
  const { publicKey } = generateKeyPairSync('ed25519');
  const pem = publicKey.export({ type: 'spki', format: 'pem' });
  return `https://gmgn.ai/ai/generateapi?pbk=${encodeURIComponent(pem)}`;
}

/** Asks for one small list. Returns what is wrong, or nothing when the key works. */
function test(key) {
  const query = new URLSearchParams({
    chain: 'sol',
    limit: '1',
    timestamp: String(Math.floor(Date.now() / 1000)),
    client_id: randomUUID(),
  });
  return new Promise((resolve) => {
    const call = request(
      `https://openapi.gmgn.ai/v1/user/smartmoney?${query}`,
      { family: 4, timeout: 15_000, headers: { 'X-APIKEY': key } },
      (response) => {
        response.resume();
        const { statusCode } = response;
        resolve(
          statusCode === 200
            ? undefined
            : statusCode === 429
              ? 'GMGN says there were too many requests. Wait five minutes and try again.'
              : statusCode === 401 || statusCode === 403
                ? "GMGN refused the key. Check that you copied all of it, that this computer's clock is right and that no IP limit is set."
                : `GMGN answered with an error (${statusCode}).`,
        );
      },
    );
    call.on('timeout', () => call.destroy());
    call.on('error', () => resolve("GMGN can't be reached."));
    call.end();
  });
}

/** Passes the key through standard input: command lines can be seen by other programs. */
function secrets(args, input = '') {
  const result = spawnSync('dotnet', ['user-secrets', ...args], {
    input,
    stdio: ['pipe', 'ignore', 'inherit'],
  });
  if (result.status !== 0) {
    stop('dotnet user-secrets failed, so nothing changed.');
  }
}

function readHidden(prompt) {
  const { stdin, stdout } = process;
  stdout.write(prompt);
  stdin.setRawMode(true);
  stdin.setEncoding('utf8');
  return new Promise((resolve) => {
    let typed = '';
    stdin.on('data', function read(chunk) {
      // Terminals wrap pasted text in markers, and arrow keys send codes. Neither belongs to the key.
      for (const char of chunk.replace(/\x1b(\[[0-9;]*[A-Za-z~]|O.)/g, '')) {
        if (char === '\u0003') {
          stdin.setRawMode(false);
          stop('\nStopped. Nothing was stored.');
        } else if (char === '\r' || char === '\n') {
          stdin.off('data', read).setRawMode(false).pause();
          stdout.write('\n');
          resolve(typed);
          return;
        } else {
          typed = char === '\b' || char === '\u007f' ? typed.slice(0, -1) : typed + char;
        }
      }
    });
  });
}

function stop(message) {
  console.error(message);
  process.exit(1);
}
