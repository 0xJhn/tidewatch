import { HttpErrorResponse } from '@angular/common/http';
import { describe as explain } from './problem';

const failed = (status: number, error?: unknown) => new HttpErrorResponse({ status, error });

describe('describe', () => {
  it('names an unreachable gateway', () =>
    expect(explain(failed(0)).title).toBe("Can't reach TideWatch"));

  it('uses the problem details a service sends', () =>
    expect(explain(failed(409, { title: 'Conflict', detail: "'ai' is taken." }))).toEqual({
      title: 'Conflict',
      detail: "'ai' is taken.",
    }));

  it('looks inside errors wrapped by a resource', () =>
    expect(explain(new Error('wrapped', { cause: failed(404) })).title).toBe('Not found'));

  it('survives a body that is not problem details', () =>
    expect(explain(failed(500, '<html>')).title).toBe('The request failed (500)'));
});

it('repeats what a service says when it only misses something, like a key', () => {
  const error = { title: 'GMGN is not connected', detail: 'Add your key first.', code: 'NoKey' };
  expect(explain(new HttpErrorResponse({ status: 503, error }))).toEqual({
    title: 'GMGN is not connected',
    detail: 'Add your key first.',
  });
});
