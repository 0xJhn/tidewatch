import { Check } from '../../core/models';
import { StateInfo } from '../../shared/format/flow-state';

export interface Followable extends StateInfo {
  /** Higher is better. */
  rank: number;
  why: string;
}

/** Sums the checks up in one word: could somebody have copied this wallet and come out well? */
export function followable(checks: Check[]): Followable {
  const why = checks.map((check) => `${check.label}: ${check.detail}.`).join(' ');
  if (!checks.length) {
    return {
      label: 'Not checked',
      meaning: "This wallet's record hasn't been looked up yet.",
      tone: 'ink-3',
      glyph: '?',
      rank: 0,
      why,
    };
  }
  if (checks.some((check) => check.level === 'Fail')) {
    return {
      label: 'Hard to copy',
      meaning: 'Copying this wallet would probably have lost money.',
      tone: 'down',
      glyph: '✕',
      rank: 1,
      why,
    };
  }
  return checks.some((check) => check.level === 'Warn')
    ? {
        label: 'With care',
        meaning: 'Good record, with something to watch.',
        tone: 'warn',
        glyph: '!',
        rank: 2,
        why,
      }
    : {
        label: 'Solid',
        meaning: 'Good record at a pace someone could follow. The past promises nothing.',
        tone: 'up',
        glyph: '✓',
        rank: 3,
        why,
      };
}
