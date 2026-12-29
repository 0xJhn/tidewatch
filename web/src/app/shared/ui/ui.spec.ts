import { inputBinding, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Stage } from '../../core/models';
import { STAGE_ORDER, STAGES } from '../format/stage';
import { Avatar } from './avatar';
import { Delta } from './delta';
import { Notice } from './notice';
import { StageBadge } from './stage-badge';
import { Suspicion } from './suspicion';
import { VolumeBar } from './volume-bar';

function render(component: Type<unknown>, inputs: Record<string, unknown>): HTMLElement {
  const fixture = TestBed.createComponent(component, {
    bindings: Object.entries(inputs).map(([name, value]) => inputBinding(name, () => value)),
  });
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('stage badge', () => {
  it.each<Stage>(['Early', 'Heating', 'Steady', 'Fading', 'OneCoin', 'Quiet'])(
    'shows %s as a word and a shape',
    (stage) => {
      const element = render(StageBadge, { stage });
      expect(element.textContent.trim()).toBe(STAGES[stage].label);
      expect(element.querySelector('path')?.getAttribute('d')).toBe(STAGES[stage].glyph);
    },
  );

  it('gives every stage its own shape and meaning', () => {
    expect(new Set(STAGE_ORDER.map((stage) => STAGES[stage].glyph)).size).toBe(6);
    expect(new Set(STAGE_ORDER.map((stage) => STAGES[stage].meaning)).size).toBe(6);
  });

  it('explains itself on hover and cleans up after', () => {
    const badge = render(StageBadge, { stage: 'OneCoin' }).querySelector('.badge')!;
    badge.dispatchEvent(new Event('pointerenter'));
    expect(document.querySelector('[role=tooltip]')?.textContent).toBe(STAGES.OneCoin.meaning);
    badge.dispatchEvent(new Event('pointerleave'));
    expect(document.querySelector('[role=tooltip]')).toBeNull();
  });
});

it('says what a volume bar shows, also without raw volume', () => {
  const label = (raw: number, trusted: number) =>
    render(VolumeBar, { raw, trusted }).querySelector('[role=img]')?.getAttribute('aria-label');
  expect(label(200_000, 50_000)).toBe('$50.0K trusted of $200K raw, 25%');
  expect(label(0, 0)).toBe('$0 trusted of $0 raw, 0%');
});

it('marks direction with a sign, not only a colour', () => {
  expect(render(Delta, { value: 4 }).textContent.trim()).toBe('+4.0%');
  expect(render(Delta, { value: -4 }).querySelector('.down')?.textContent).toBe('-4.0%');
  expect(render(Delta, { value: 0.01 }).querySelector('.flat')).not.toBeNull();
});

it('falls back to a letter when an image is missing, unsafe or broken', async () => {
  expect(render(Avatar, { url: null, symbol: 'goat' }).textContent.trim()).toBe('G');
  expect(render(Avatar, { url: 'javascript:1', symbol: '' }).textContent.trim()).toBe('?');

  const element = render(Avatar, { url: 'https://example.test/x.png', symbol: 'goat' });
  const image = element.querySelector('img')!;
  expect(image.referrerPolicy || image.getAttribute('referrerpolicy')).toBe('no-referrer');
  image.dispatchEvent(new Event('error'));
  TestBed.tick();
  expect(element.querySelector('img')).toBeNull();
  expect(element.textContent.trim()).toBe('G');
});

it('lists the reasons for suspicion where a keyboard can reach them', () => {
  const element = render(Suspicion, {
    level: 'High',
    flags: [{ code: 'x', label: 'Few wallets', detail: '9 trades each' }],
  });
  const level = element.querySelector<HTMLElement>('[tabindex="0"]')!;
  level.dispatchEvent(new Event('focus'));
  expect(document.querySelector('[role=tooltip]')?.textContent).toContain(
    'Few wallets: 9 trades each',
  );
  level.dispatchEvent(new Event('blur'));
});

it('announces failures and offers another try', () => {
  const element = render(Notice, { failure: new Error('x') });
  expect(element.getAttribute('role')).toBe('alert');
  expect(element.querySelector('button')?.textContent).toBe('Try again');
});
