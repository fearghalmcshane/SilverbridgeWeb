const assert = require('node:assert/strict');
const test = require('node:test');
const { fetchNewsPage, fetchNewsArticle, formatClubDate } = require('../newsApi.ts');

const summary = {
  id: 'article-1',
  title: 'A day at the club',
  slug: 'a-day-at-the-club',
  summary: 'Club news summary.',
  categoryName: 'Club news',
  publishedAtUtc: '2026-07-01T23:30:00Z',
  featuredImageUrl: null,
};

const article = {
  ...summary,
  content: 'First paragraph.\n\nSecond paragraph.',
  authorFirstName: 'Club',
  authorLastName: 'Reporter',
  media: [{
    mediaId: 'photo-1',
    blobUrl: 'https://media.example.test/photo.jpg',
    mediaType: 'image',
    altText: 'Players at the club',
    displayOrder: 0,
  }],
  matchReport: null,
};

test('news list requests the selected page and accepts image-less articles', async (t) => {
  const request = t.mock.method(globalThis, 'fetch', async () =>
    Response.json({ articles: [summary], totalCount: 17 }));

  const result = await fetchNewsPage('https://api.example.test/', 2);

  assert.equal(request.mock.calls[0].arguments[0],
    'https://api.example.test/news/articles?page=2&pageSize=8');
  assert.deepEqual(result, { articles: [summary], totalCount: 17 });
});

test('article detail encodes the slug and retains plain text, media and match scores', async (t) => {
  const matchReport = {
    homeTeam: 'Silverbridge',
    awayTeam: 'Visitors',
    homeGoals: 2,
    homePoints: 12,
    awayGoals: 1,
    awayPoints: 9,
    competition: 'League',
    venue: null,
    matchDateUtc: null,
  };
  const expected = { ...article, matchReport };
  const request = t.mock.method(globalThis, 'fetch', async () => Response.json(expected));

  assert.deepEqual(await fetchNewsArticle('https://api.example.test', 'news / story'), expected);
  assert.equal(request.mock.calls[0].arguments[0],
    'https://api.example.test/news/articles/news%20%2F%20story');
});

test('HTTP errors and malformed list, media and score responses are surfaced', async (t) => {
  const request = t.mock.method(globalThis, 'fetch', async () => new Response(null, { status: 404 }));
  await assert.rejects(fetchNewsArticle('https://api.example.test', 'missing'), /no longer available/);
  await assert.rejects(fetchNewsPage('https://api.example.test', 1), /Check the API URL/);

  request.mock.mockImplementation(async () => new Response(null, { status: 503 }));
  await assert.rejects(fetchNewsPage('https://api.example.test', 1), /HTTP 503/);

  for (const invalid of [
    { articles: [null], totalCount: 1 },
    { articles: [{ ...summary, publishedAtUtc: 'bad-date' }], totalCount: 1 },
    { articles: [summary], totalCount: -1 },
  ]) {
    request.mock.mockImplementation(async () => Response.json(invalid));
    await assert.rejects(fetchNewsPage('https://api.example.test', 1), /invalid news list/);
  }

  for (const invalid of [
    { ...article, media: [{}] },
    { ...article, content: null },
    { ...article, matchReport: { homeTeam: 'Harps' } },
  ]) {
    request.mock.mockImplementation(async () => Response.json(invalid));
    await assert.rejects(fetchNewsArticle('https://api.example.test', 'story'), /invalid news article/);
  }
});

test('cancelling navigation aborts its in-flight news request', async (t) => {
  const controller = new AbortController();
  t.mock.method(globalThis, 'fetch', async (_url, { signal }) => new Promise((_resolve, reject) => {
    signal.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError')));
  }));
  const request = fetchNewsPage('https://api.example.test', 1, controller.signal);
  controller.abort();
  await assert.rejects(request, { name: 'AbortError' });
});

test('news requests time out with a useful retry message', async (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] });
  t.mock.method(globalThis, 'fetch', async (_url, { signal }) => new Promise((_resolve, reject) => {
    signal.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError')));
  }));
  const request = fetchNewsPage('https://api.example.test', 1);
  const rejection = assert.rejects(request, /timed out/);
  t.mock.timers.tick(20_000);
  await rejection;
});

test('publication dates use the club time zone across Dublin midnight', () => {
  assert.equal(formatClubDate('2026-07-01T23:30:00Z'), '2 Jul 2026');
  assert.equal(formatClubDate(null), '');
});
