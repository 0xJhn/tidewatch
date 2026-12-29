import { addKeywords, toDraft, toSlug, whatIsMissing } from './theme-form';

it('makes slugs the API accepts', () => {
  expect(toSlug('AI & Agents!')).toBe('ai-agents');
  expect(toSlug('  Café  2 ')).toBe('cafe-2');
  expect(toSlug('🐸')).toBe('');
});

it('splits, tidies and de-duplicates keywords', () =>
  expect(addKeywords(['dog'], ' Shiba Inu, DOG,,\nbonk ')).toEqual(['dog', 'shiba inu', 'bonk']));

it('says what is missing', () => {
  const draft = toDraft(null);
  expect(whatIsMissing(draft)).toBe('Give the theme a name.');
  expect(whatIsMissing({ ...draft, name: '🐸' })).toContain('letter or digit');
  expect(whatIsMissing({ ...draft, name: 'Frogs' })).toContain('emoji');
  expect(whatIsMissing({ ...draft, name: 'Frogs', icon: '🐸' })).toBeNull();
});
