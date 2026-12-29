import { CheckLevel } from '../../core/models';
import { followable } from './followable';

const label = (...levels: CheckLevel[]) =>
  followable(levels.map((level) => ({ code: level, label: 'Pace', level, detail: 'Fast' }))).label;

it('lets the worst check decide', () => {
  expect([label(), label('Pass'), label('Pass', 'Warn'), label('Pass', 'Warn', 'Fail')]).toEqual([
    'Not checked',
    'Solid',
    'With care',
    'Hard to copy',
  ]);
});
