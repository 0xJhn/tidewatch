import { HttpErrorResponse } from '@angular/common/http';
import {
  DiscoveryStatus,
  FlowStatus,
  ThemesStatus,
  Timeline,
  TrustStatus,
} from '../../core/models';

export type HealthState = 'ok' | 'warning' | 'down';

export interface ServiceHealth {
  name: string;
  job: string;
  state: HealthState;
  facts: string[];
  error: string | null;
  /** When this service last did its work, if it says so. */
  lastWorkedAt: string | null;
}

/** What one service said when asked, or why it didn't answer. */
export type Answer<T> = { value: T } | { failure: unknown };

interface Report {
  facts: string[];
  error: string | null;
  lastWorkedAt: string | null;
}

export function judge<T>(
  name: string,
  job: string,
  answer: Answer<T>,
  read: (value: T) => Report,
): ServiceHealth {
  if ('failure' in answer) {
    return {
      name,
      job,
      state: 'down',
      facts: [],
      error: whyDown(answer.failure),
      lastWorkedAt: null,
    };
  }
  const report = read(answer.value);
  return { name, job, state: report.error ? 'warning' : 'ok', ...report };
}

export const readDiscovery = (status: DiscoveryStatus): Report => ({
  facts: [`${status.trackedTokens} tokens tracked`],
  error: status.lastError,
  lastWorkedAt: status.lastRefreshAt,
});

export const readFlow = ({ source, feeds }: FlowStatus): Report => ({
  facts: source.hasKey
    ? [
        `${feeds.length} feeds`,
        source.planLimit
          ? `your GMGN plan allows ${source.planLimit} units a second`
          : 'plan not known yet',
      ]
    : ['Waiting for your GMGN key'],
  error: source.message,
  lastWorkedAt: source.lastAnswerAt,
});

export const readThemes = (status: ThemesStatus): Report => ({
  facts: [
    `${status.assigned} sorted`,
    `${status.unsorted} unsorted`,
    status.copilot.enabled
      ? `Copilot on, ${status.copilot.promptsToday} of ${status.copilot.dailyLimit} prompts`
      : 'Copilot off',
  ],
  error: status.copilot.lastError,
  lastWorkedAt: null,
});

export const readTrust = (status: TrustStatus): Report => ({
  facts: [`${status.scored} scored`, `${status.medium} medium`, `${status.high} high suspicion`],
  error: status.lastError,
  lastWorkedAt: status.lastDeepCheckAt,
});

export const readRadar = (timeline: Timeline): Report => ({
  facts: [`${timeline.points} moments recorded`],
  error: null,
  lastWorkedAt: timeline.to,
});

function whyDown(failure: unknown): string {
  if (failure instanceof HttpErrorResponse && failure.status > 0) {
    return `Answered with error ${failure.status}`;
  }
  return "Doesn't answer";
}
