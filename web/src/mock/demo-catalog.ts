import {
  Assignment,
  AssignmentMethod,
  Theme,
  ThemeDraft,
  ThemeSuggestion,
} from '../app/core/models';
import { DEMO_TOKENS } from './demo-market';
import { DEMO_THEMES } from './demo-themes';
import { seeded } from './random';

const METHODS: AssignmentMethod[] = ['Keyword', 'Keyword', 'SourceHint', 'Copilot'];

/** Themes you can really edit in the demo. The radar itself keeps its fixed cast. */
export class DemoCatalog {
  private themes = DEMO_THEMES.map(({ slug, name, icon, description, keywords }) => ({
    slug,
    name,
    icon,
    description,
    keywords,
    isBuiltIn: true,
  }));
  private words: ThemeSuggestion[] = [
    { word: 'winter', tokenCount: 7, examples: ['Winter Coat', 'Snowy Owl Post', 'Frostbite'] },
    { word: 'gargoyle', tokenCount: 4, examples: ['Gargoyle', 'Stone Gargoyle', 'Garg'] },
  ];
  private readonly assignments: Assignment[] = DEMO_TOKENS.map((token) => ({
    tokenAddress: token.address,
    name: token.name,
    symbol: token.symbol,
    themeSlug: token.themeSlug,
    method: METHODS[Math.floor(seeded(`how-${token.symbol}`) * METHODS.length)]!,
    assignedAt: new Date(token.bornAt).toISOString(),
  }));

  list(): Theme[] {
    return this.themes.map((theme) => ({ ...theme, tokenCount: this.tokens(theme.slug).length }));
  }

  tokens(slug: string): Assignment[] {
    return this.assignments.filter((assignment) => assignment.themeSlug === slug);
  }

  suggestions(): ThemeSuggestion[] {
    return this.words;
  }

  has(slug: string): boolean {
    return this.themes.some((theme) => theme.slug === slug);
  }

  create(slug: string, draft: ThemeDraft): void {
    const { name, icon, description, keywords } = draft;
    this.themes.push({
      slug,
      name,
      icon: icon ?? '',
      description: description ?? '',
      keywords,
      isBuiltIn: false,
    });
  }

  update(slug: string, draft: ThemeDraft): void {
    this.themes = this.themes.map((theme) =>
      theme.slug === slug
        ? { ...theme, ...draft, icon: draft.icon ?? '', description: draft.description ?? '' }
        : theme,
    );
  }

  remove(slug: string): void {
    this.themes = this.themes.filter((theme) => theme.slug !== slug);
    this.tokens(slug).forEach((assignment) => (assignment.themeSlug = 'unsorted'));
  }

  assign(address: string, themeSlug: string): void {
    const found = this.assignments.find((assignment) => assignment.tokenAddress === address);
    if (found) Object.assign(found, { themeSlug, method: 'Manual' });
  }

  accept(word: string, name: string, icon: string): void {
    this.create(word, { name, icon, description: '', keywords: [word] });
    this.words = this.words.filter((suggestion) => suggestion.word !== word);
  }

  status() {
    const unsorted = this.tokens('unsorted').length;
    return {
      assigned: this.assignments.length - unsorted,
      unsorted,
      copilot: { enabled: true, promptsToday: 14, dailyLimit: 50, lastError: null },
    };
  }
}
