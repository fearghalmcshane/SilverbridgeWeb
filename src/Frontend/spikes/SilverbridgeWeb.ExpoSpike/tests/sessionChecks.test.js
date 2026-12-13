const assert = require('node:assert/strict');
const test = require('node:test');
const { fetchProtectedPermissions } = require('../sessionChecks.ts');

test('fresh-token check bypasses the Clerk cache and uses that token for the API', async (t) => {
  let tokenOptions;
  const request = t.mock.method(globalThis, 'fetch', async () =>
    Response.json({ permissions: ['news:read'] }));

  const permissions = await fetchProtectedPermissions(
    'https://api.example.test',
    async (options) => {
      tokenOptions = options;
      return 'fresh-test-token';
    },
    true,
  );

  assert.deepEqual(tokenOptions, { skipCache: true });
  assert.deepEqual(permissions, ['news:read']);
  const [url, options] = request.mock.calls[0].arguments;
  assert.equal(url, 'https://api.example.test/users/permissions');
  assert.equal(new Headers(options.headers).get('Authorization'), 'Bearer fresh-test-token');
});

test('a missing session token never sends an API request', async (t) => {
  const request = t.mock.method(globalThis, 'fetch');

  await assert.rejects(
    fetchProtectedPermissions('https://api.example.test/', async () => null),
    /Sign in again/,
  );

  assert.equal(request.mock.callCount(), 0);
});

test('API rejection and malformed permissions are reported instead of showing success', async (t) => {
  const request = t.mock.method(globalThis, 'fetch', async () => new Response(null, { status: 401 }));

  await assert.rejects(
    fetchProtectedPermissions('https://api.example.test/', async () => 'test-token'),
    /HTTP 401/,
  );

  request.mock.mockImplementation(async () => Response.json({ permissions: [35] }));

  await assert.rejects(
    fetchProtectedPermissions('https://api.example.test/', async () => 'test-token'),
    /valid permissions collection/,
  );
});
