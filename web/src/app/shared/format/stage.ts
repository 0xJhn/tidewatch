import { Stage } from '../../core/models';

export interface StageInfo {
  label: string;
  meaning: string;
  /** Name of the colour token, `--stage-…`. */
  tone: string;
  /** Stroke path on a 16 x 12 grid: what the tide does at this stage. */
  glyph: string;
}

export const STAGES: Readonly<Record<Stage, StageInfo>> = {
  Early: {
    label: 'Early',
    meaning: 'Trusted volume has started to rise above normal, but the move is not broad yet.',
    tone: 'early',
    glyph: 'M1 10h4c4 0 5-6 10-6M11.500 1.500 15 4l-2.500 3.500',
  },
  Heating: {
    label: 'Heating',
    meaning:
      'Trusted volume is at least double its normal hour, and many coins are rising together.',
    tone: 'heating',
    glyph:
      'M1 10.500c3.500 0 3.500-9 8.500-9 3.500 0 5.500 2.500 5.500 5.500-1.500-1.500-4-1.500-5 .5',
  },
  Steady: {
    label: 'Steady',
    meaning: 'Trusted volume is close to normal for this theme.',
    tone: 'steady',
    glyph: 'M1 6c2.300-4 4.700-4 7 0s4.700 4 7 0',
  },
  Fading: {
    label: 'Fading',
    meaning: 'Trusted volume has dropped below its normal hour.',
    tone: 'fading',
    glyph: 'M1 2c6 0 5 7.500 13 7.500M11 6.500l3.500 3-3.500 2',
  },
  OneCoin: {
    label: 'One coin',
    meaning: 'A single coin makes most of the volume, so this is not a move of the whole theme.',
    tone: 'onecoin',
    glyph: 'M1 10.500h14M5 4.500a3 3 0 1 0 6 0 3 3 0 1 0-6 0',
  },
  Quiet: {
    label: 'Quiet',
    meaning: 'Too few coins traded, or there is no normal hour to compare with yet.',
    tone: 'quiet',
    glyph: 'M1 8h14',
  },
};

export const STAGE_ORDER = Object.keys(STAGES) as Stage[];
