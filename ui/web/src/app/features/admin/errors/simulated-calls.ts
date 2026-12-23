export interface SimulatedCall {
  readonly name: string;
  readonly description: string;
  // The status the browser should see; 0 when no response arrives.
  readonly expected: number;
  readonly method: 'GET' | 'POST' | 'DELETE';
  readonly path: string;
  readonly body?: string;
  readonly contentType?: string;
  readonly repeat?: number;
  readonly timeoutMs?: number;
}

export interface SimulatedCallGroup {
  readonly title: string;
  readonly calls: readonly SimulatedCall[];
}

const ERRORS = '/operations/admin/errors';

const get = (path: string) => ({ method: 'GET', path }) as const;

const post = (body: string, contentType = 'application/json') =>
  ({ method: 'POST', path: ERRORS, body, contentType }) as const;

// The kinds are the Operations module's SimulatedError enum.
const simulate = (kind: string) => post(JSON.stringify({ kind, note: 'From the admin page' }));

export const SIMULATED_CALL_GROUPS: readonly SimulatedCallGroup[] = [
  {
    title: 'Health',
    calls: [
      {
        name: 'Health checks',
        description: 'Every check by name. 503 when one of them fails.',
        expected: 200,
        ...get('/operations/admin/health'),
      },
    ],
  },
  {
    title: 'Refused requests',
    calls: [
      {
        name: 'Invalid input',
        description: 'The validator names every empty field.',
        expected: 400,
        ...post('{}'),
      },
      {
        name: 'Broken business rule',
        description: 'The handler refuses, with the code of the rule.',
        expected: 400,
        ...simulate('BrokenRule'),
      },
      {
        name: 'Not signed in',
        description: 'The handler asks for a signed-in user.',
        expected: 401,
        ...simulate('NotSignedIn'),
      },
      {
        name: 'Not allowed',
        description: 'The user may not do this.',
        expected: 403,
        ...simulate('NotAllowed'),
      },
      {
        name: 'Record not found',
        description: 'The handler finds no such record.',
        expected: 404,
        ...simulate('NotFound'),
      },
      {
        name: 'Conflict',
        description: 'The record is already in another state.',
        expected: 409,
        ...simulate('Conflict'),
      },
      {
        name: 'Broken JSON',
        description: 'The body cannot be read.',
        expected: 400,
        ...post('{ not json'),
      },
      {
        name: 'Wrong content type',
        description: 'The body is sent as plain text.',
        expected: 415,
        ...post('hello', 'text/plain'),
      },
      {
        name: 'Wrong method',
        description: 'DELETE on an address that only accepts POST.',
        expected: 405,
        method: 'DELETE',
        path: ERRORS,
      },
      {
        name: 'Unknown address',
        description: 'The API has no such address.',
        expected: 404,
        ...get(`${ERRORS}/no-such-address`),
      },
    ],
  },
  {
    title: 'Server failures',
    calls: [
      {
        name: 'Failure returned by a handler',
        description: 'The handler reports a failure without an exception.',
        expected: 500,
        ...simulate('UnexpectedFailure'),
      },
      {
        name: 'Exception in a command handler',
        description: 'Thrown after validation, inside the handler.',
        expected: 500,
        ...simulate('HandlerException'),
      },
      {
        name: 'Exception in an endpoint',
        description: 'Thrown before any handler runs.',
        expected: 500,
        ...get(`${ERRORS}/exception`),
      },
      {
        name: 'Database exception',
        description: 'Postgres refuses a query that divides by zero.',
        expected: 500,
        ...get(`${ERRORS}/database`),
      },
    ],
  },
  {
    title: 'Background events',
    calls: [
      {
        name: 'Event handled',
        description: 'Publishes an event. Follow its trace to the handler.',
        expected: 202,
        ...simulate('EventHandled'),
      },
      {
        name: 'Event that keeps failing',
        description: 'Accepted, then retried three times and stored as a failed message.',
        expected: 202,
        ...simulate('EventFails'),
      },
    ],
  },
  {
    title: 'Between the browser and the API',
    calls: [
      {
        name: 'Too many requests',
        description: 'Two calls in a row. The second is over a limit of its own.',
        expected: 429,
        repeat: 2,
        ...get(`${ERRORS}/too-many-requests`),
      },
      {
        name: 'API is down',
        description: 'The call goes to an address where nothing listens.',
        expected: 502,
        ...get(`${ERRORS}/unreachable`),
      },
      {
        name: 'Request timeout',
        description: 'The API takes 30 seconds, the browser gives up after 2.',
        expected: 0,
        timeoutMs: 2000,
        ...get(`${ERRORS}/slow`),
      },
    ],
  },
];
