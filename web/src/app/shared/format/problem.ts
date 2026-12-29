import { HttpErrorResponse } from '@angular/common/http';

export interface Problem {
  title: string;
  detail: string;
}

/** Turns a failed request into words that say what to do. Resources wrap the cause, so unwrap it. */
export function describe(error: unknown): Problem {
  const cause = error instanceof Error && error.cause ? error.cause : error;
  if (!(cause instanceof HttpErrorResponse)) {
    return { title: 'Something broke on this page', detail: 'Try again, or reload the page.' };
  }
  if (cause.status === 0 || cause.status === 504) {
    return {
      title: "Can't reach TideWatch",
      detail: 'Check that the gateway is running, then try again.',
    };
  }
  const body = cause.error as { title?: unknown; detail?: unknown; code?: unknown } | null;
  // A service that is up but misses something says so with a code. Its own words are the best ones.
  if (cause.status === 502 || (cause.status === 503 && !body?.code)) {
    return {
      title: "The service behind this page isn't answering",
      detail: 'See System for which one is down.',
    };
  }
  if (cause.status === 404) {
    return { title: 'Not found', detail: 'It may have been removed, or not recorded yet.' };
  }
  return {
    title: typeof body?.title === 'string' ? body.title : `The request failed (${cause.status})`,
    detail: typeof body?.detail === 'string' ? body.detail : 'Try again in a moment.',
  };
}
