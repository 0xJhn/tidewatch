import { Theme, ThemeDraft } from '../../core/models';

export const UNSORTED = 'unsorted';

export function toSlug(name: string): string {
  return name
    .normalize('NFD')
    .toLowerCase()
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
}

/** Adds typed or pasted keywords, split on commas and lines, lower case and without doubles. */
export function addKeywords(existing: string[], typed: string): string[] {
  const added = typed
    .split(/[,\n]/)
    .map((word) => word.trim().toLowerCase())
    .filter(Boolean);
  return [...new Set([...existing, ...added])];
}

export function toDraft(theme: Theme | null): ThemeDraft {
  return {
    name: theme?.name ?? '',
    icon: theme?.icon ?? '',
    description: theme?.description ?? '',
    keywords: theme?.keywords ?? [],
  };
}

/** What still has to be fixed before saving, or null when the draft is fine. */
export function whatIsMissing(draft: ThemeDraft): string | null {
  if (!draft.name.trim()) return 'Give the theme a name.';
  if (!toSlug(draft.name)) return 'The name needs at least one letter or digit.';
  if (!draft.icon?.trim()) return 'Pick an emoji for the theme.';
  if (draft.keywords.some((word) => word.length > 40)) return 'Keep keywords under 40 characters.';
  return null;
}
