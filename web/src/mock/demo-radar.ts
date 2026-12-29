import {
  HistoryPoint,
  RadarView,
  ReportCard,
  Stage,
  StageSignal,
  ThemeDetail,
  ThemeRow,
} from '../app/core/models';
import { DEMO_TOKENS, DemoToken, priceChange, snapshotAt, volumeAt } from './demo-market';
import { DEMO_THEMES } from './demo-themes';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const STEP = 10 * MINUTE;
const TRUSTED_SHARE = { Low: 1, Medium: 0.5, High: 0 };

/** The demo pretends it has been recording since a day and a half before the page opened. */
export const RECORDED_SINCE = Date.now() - 36 * HOUR;

const tokensOf = new Map(
  DEMO_THEMES.map((theme) => [
    theme.slug,
    DEMO_TOKENS.filter((token) => token.themeSlug === theme.slug),
  ]),
);
const sum = (values: number[]) => values.reduce((total, value) => total + value, 0);

function median(values: number[]): number {
  const sorted = [...values].sort((a, b) => a - b);
  const middle = Math.floor(sorted.length / 2);
  return sorted.length % 2 ? sorted[middle]! : (sorted[middle - 1]! + sorted[middle]!) / 2;
}

const trustedOf = (token: DemoToken, at: number) =>
  volumeAt(token, at) * TRUSTED_SHARE[token.suspicion];
const rawTotal = (slug: string, at: number) => sum(tokensOf.get(slug)!.map((t) => volumeAt(t, at)));
const trustedTotal = (slug: string, at: number) =>
  sum(tokensOf.get(slug)!.map((t) => trustedOf(t, at)));

const normals = new Map(
  DEMO_THEMES.map(({ slug }) => {
    const day = Array.from({ length: 48 }, (_, i) =>
      trustedTotal(slug, RECORDED_SINCE + i * 0.75 * HOUR),
    );
    return [slug, median(day)];
  }),
);

function stageOf(growth: number, rising: number, tokens: number, topShare: number): Stage {
  if (tokens < 3) return 'Quiet';
  if (growth >= 1.3 && topShare > 0.6) return 'OneCoin';
  if (growth >= 1.8 && rising >= 3 && rising / tokens >= 0.4) return 'Heating';
  if (growth >= 1.25) return 'Early';
  return growth < 0.75 ? 'Fading' : 'Steady';
}

function rowAt(theme: (typeof DEMO_THEMES)[number], at: number): ThemeRow {
  const tokens = tokensOf.get(theme.slug)!;
  const trusted = tokens.map((token) => trustedOf(token, at));
  const total = sum(trusted);
  const normal = normals.get(theme.slug)!;
  const changes = tokens.map((token) => priceChange(token, at - HOUR, at));
  const rising = changes.filter((value) => value > 0).length;
  const growth = tokens.length < 3 ? null : total / normal;
  const topTokenShare = total > 0 ? Math.max(...trusted) / total : 0;
  const stage = stageOf(growth ?? 0, rising, tokens.length, topTokenShare);
  const facts = `${rising} of ${tokens.length} coins rising, ${(growth ?? 0).toFixed(1)}x normal volume`;
  const reasons: Record<Stage, string> = {
    Early: `Picking up: ${facts}`,
    Heating: facts,
    Steady: `Business as usual: ${facts}`,
    Fading: `Cooling down: ${facts}`,
    OneCoin: `One coin makes ${Math.round(topTokenShare * 100)}% of the volume, ${facts}`,
    Quiet: `Only ${tokens.length} coins traded in the last hour`,
  };
  return {
    slug: theme.slug,
    name: theme.name,
    icon: theme.icon,
    stage,
    reason: reasons[stage],
    rawVolumeH1: rawTotal(theme.slug, at),
    trustedVolumeH1: total,
    normalVolumeH1: normal,
    growth,
    tokensRising: rising,
    tokenCount: tokens.length,
    newTokensH24: tokens.filter((token) => at - token.bornAt < 24 * HOUR).length,
    topTokenShare,
    medianPriceChangeH1: median(changes),
    sparkline: Array.from({ length: 24 }, (_, i) =>
      trustedTotal(theme.slug, at - (23 - i) * 15 * MINUTE),
    ),
  };
}

const STAGE_ORDER: Stage[] = ['Heating', 'Early', 'OneCoin', 'Steady', 'Fading', 'Quiet'];

export function viewAt(at: number, isLive: boolean): RadarView {
  const themes = DEMO_THEMES.map((theme) => rowAt(theme, at)).sort(
    (a, b) =>
      STAGE_ORDER.indexOf(a.stage) - STAGE_ORDER.indexOf(b.stage) ||
      (b.growth ?? 0) - (a.growth ?? 0),
  );
  return {
    asOf: new Date(at).toISOString(),
    isLive,
    tokensTracked: DEMO_TOKENS.length,
    rawVolumeH1: sum(themes.map((theme) => theme.rawVolumeH1)),
    trustedVolumeH1: sum(themes.map((theme) => theme.trustedVolumeH1)),
    themes,
  };
}

export function detailAt(slug: string, at: number, hours: number): ThemeDetail | null {
  const theme = DEMO_THEMES.find((candidate) => candidate.slug === slug);
  if (!theme) return null;
  const from = Math.max(RECORDED_SINCE, at - hours * HOUR);
  const points = 120;
  const history: HistoryPoint[] = Array.from({ length: points }, (_, i) => {
    const moment = from + ((at - from) * i) / (points - 1);
    const row = rowAt(theme, moment);
    return {
      at: new Date(moment).toISOString(),
      rawVolumeH1: row.rawVolumeH1,
      trustedVolumeH1: row.trustedVolumeH1,
      growth: row.growth,
      stage: row.stage,
    };
  });
  const tokens = tokensOf
    .get(slug)!
    .map((token) => {
      const now = snapshotAt(token, at);
      return {
        address: token.address,
        name: token.name,
        symbol: token.symbol,
        imageUrl: null,
        url: `https://dexscreener.com/solana/${token.address}`,
        priceUsd: now.priceUsd,
        volumeH1: now.volumeH1,
        liquidityUsd: now.liquidityUsd,
        marketCapUsd: now.marketCapUsd,
        priceChangeH1: now.priceChangeH1,
        priceChangeH24: now.priceChangeH24,
        ageHours: (at - token.bornAt) / HOUR,
        suspicion: token.suspicion,
        flags: token.flags,
      };
    })
    .sort((a, b) => b.volumeH1 - a.volumeH1);
  return { ...rowAt(theme, at), asOf: new Date(at).toISOString(), history, tokens };
}

const HORIZONS = [1, 24];
const moved = (slug: string, from: number, hours: number) =>
  median(tokensOf.get(slug)!.map((token) => priceChange(token, from, from + hours * HOUR)));

const found: StageSignal[] = [];
const stages = new Map<string, Stage>();
let scannedTo = RECORDED_SINCE;

/** Stage changes up to now, newest first. Each stretch of time is only scanned once. */
export function signalsUntil(now: number): StageSignal[] {
  for (; scannedTo + STEP <= now; scannedTo += STEP) {
    const at = scannedTo + STEP;
    for (const theme of DEMO_THEMES) {
      const row = rowAt(theme, at);
      const before = stages.get(theme.slug);
      stages.set(theme.slug, row.stage);
      if (!before || before === row.stage) continue;
      found.unshift({
        id: `${theme.slug}-${at}`,
        at: new Date(at).toISOString(),
        themeSlug: theme.slug,
        themeName: theme.name,
        icon: theme.icon,
        from: before,
        to: row.stage,
        reason: row.reason,
        outcomes: [],
      });
    }
  }
  return found.map((signal) => ({ ...signal, outcomes: outcomesOf(signal, now) }));
}

function outcomesOf(signal: StageSignal, now: number) {
  if (signal.to !== 'Early' && signal.to !== 'Heating') return [];
  const at = Date.parse(signal.at);
  return HORIZONS.filter((hours) => at + hours * HOUR <= now).map((horizonHours) => {
    const medianPriceChange = moved(signal.themeSlug, at, horizonHours);
    return { horizonHours, medianPriceChange, wasRight: medianPriceChange > 0 };
  });
}

export function reportCardAt(now: number): ReportCard {
  const predictions = signalsUntil(now).filter((s) => s.to === 'Early' || s.to === 'Heating');
  const hitRate = (changes: number[]) =>
    changes.length ? (100 * changes.filter((value) => value > 0).length) / changes.length : null;
  return {
    graded: predictions.filter((signal) => signal.outcomes.length).length,
    pending: predictions.filter((signal) => !signal.outcomes.length).length,
    horizons: HORIZONS.map((horizonHours) => {
      const graded = predictions.filter((s) =>
        s.outcomes.some((o) => o.horizonHours === horizonHours),
      );
      const ours = graded.map(
        (s) => s.outcomes.find((o) => o.horizonHours === horizonHours)!.medianPriceChange,
      );
      const leaders = graded.map((signal) => {
        const at = Date.parse(signal.at);
        const busiest = DEMO_THEMES.reduce((a, b) =>
          rawTotal(a.slug, at) >= rawTotal(b.slug, at) ? a : b,
        );
        return moved(busiest.slug, at, horizonHours);
      });
      return {
        horizonHours,
        signals: ours.length,
        right: ours.filter((value) => value > 0).length,
        hitRate: hitRate(ours),
        medianPriceChange: ours.length ? median(ours) : null,
        baselineHitRate: hitRate(leaders),
        baselineMedianPriceChange: leaders.length ? median(leaders) : null,
      };
    }),
  };
}
