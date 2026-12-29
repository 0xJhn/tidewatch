export interface Theme {
  slug: string;
  name: string;
  icon: string | null;
  description: string | null;
  keywords: string[];
  isBuiltIn: boolean;
  tokenCount: number;
}

export type ThemeDraft = Pick<Theme, 'name' | 'icon' | 'description' | 'keywords'>;

export type AssignmentMethod = 'SourceHint' | 'Keyword' | 'Copilot' | 'Manual';

export interface Assignment {
  tokenAddress: string;
  name: string;
  symbol: string;
  themeSlug: string;
  method: AssignmentMethod;
  assignedAt: string;
}

export interface ThemeSuggestion {
  word: string;
  tokenCount: number;
  examples: string[];
}

export interface CopilotStatus {
  enabled: boolean;
  promptsToday: number;
  dailyLimit: number;
  lastError: string | null;
}

export interface ThemesStatus {
  assigned: number;
  unsorted: number;
  copilot: CopilotStatus;
}
