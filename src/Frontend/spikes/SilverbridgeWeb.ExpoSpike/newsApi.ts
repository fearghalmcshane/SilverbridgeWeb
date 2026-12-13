import { getApiBaseUrl } from './sessionChecks.ts';

export type NewsSummary = {
  id: string;
  title: string;
  summary: string;
  slug: string;
  categoryName: string;
  publishedAtUtc: string | null;
  featuredImageUrl?: string | null;
};

type MatchReport = {
  homeTeam: string;
  awayTeam: string;
  homeGoals: number;
  homePoints: number;
  awayGoals: number;
  awayPoints: number;
  competition: string | null;
  venue: string | null;
  matchDateUtc: string | null;
};

export type NewsArticle = NewsSummary & {
  content: string;
  authorFirstName: string;
  authorLastName: string;
  media: {
    mediaId: string;
    blobUrl: string;
    mediaType: string;
    altText: string | null;
    displayOrder: number;
  }[];
  matchReport: MatchReport | null;
};

export type NewsPage = {
  articles: NewsSummary[];
  totalCount: number;
};

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function isNullableText(value: unknown): value is string | null {
  return value === null || typeof value === 'string';
}

function isDate(value: unknown): value is string | null {
  return value === null ||
    (typeof value === 'string' && Number.isFinite(Date.parse(value)));
}

function isSummary(value: unknown): value is NewsSummary {
  return isRecord(value) &&
    ['id', 'title', 'summary', 'slug', 'categoryName'].every(
      (key) => typeof value[key] === 'string',
    ) &&
    isDate(value.publishedAtUtc) &&
    (value.featuredImageUrl === undefined || isNullableText(value.featuredImageUrl));
}

function isArticle(value: unknown): value is NewsArticle {
  if (!isRecord(value)) return false;
  return typeof value.content === 'string' &&
    typeof value.authorFirstName === 'string' && typeof value.authorLastName === 'string' &&
    Array.isArray(value.media) &&
    value.media.every((media: unknown) => isRecord(media) &&
      typeof media.mediaId === 'string' && typeof media.blobUrl === 'string' &&
      typeof media.mediaType === 'string' && isNullableText(media.altText) &&
      typeof media.displayOrder === 'number' && Number.isFinite(media.displayOrder)) &&
    isMatchReport(value.matchReport) && isSummary(value);
}

function isMatchReport(value: unknown): value is MatchReport | null {
  return value === null || (isRecord(value) &&
    typeof value.homeTeam === 'string' && typeof value.awayTeam === 'string' &&
    ['homeGoals', 'homePoints', 'awayGoals', 'awayPoints'].every(
      (key) => typeof value[key] === 'number' && Number.isInteger(value[key]) &&
        Number(value[key]) >= 0,
    ) &&
    isNullableText(value.competition) && isNullableText(value.venue) &&
    isDate(value.matchDateUtc));
}

async function requestNews(
  url: string,
  signal?: AbortSignal,
  notFoundMessage = 'The news endpoint could not be found. Check the API URL.',
): Promise<unknown> {
  const controller = new AbortController();
  const cancel = () => controller.abort();
  signal?.addEventListener('abort', cancel);
  if (signal?.aborted) controller.abort();
  const timeout = setTimeout(cancel, 20_000);

  try {
    const response = await fetch(url, { signal: controller.signal });
    if (!response.ok) {
      throw new Error(response.status === 404
        ? notFoundMessage
        : `News request failed with HTTP ${response.status}. Please try again.`);
    }
    return await response.json();
  } catch (error) {
    if (controller.signal.aborted && !signal?.aborted) {
      throw new Error('The news request timed out. Check your connection and try again.');
    }
    throw error;
  } finally {
    clearTimeout(timeout);
    signal?.removeEventListener('abort', cancel);
  }
}

export async function fetchNewsPage(
  apiBaseUrl: string,
  page: number,
  signal?: AbortSignal,
): Promise<NewsPage> {
  const result = await requestNews(
    `${getApiBaseUrl(apiBaseUrl)}news/articles?page=${page}&pageSize=8`, signal,
  );
  if (!isRecord(result) || !Array.isArray(result.articles) ||
      !result.articles.every(isSummary) ||
      typeof result.totalCount !== 'number' || !Number.isInteger(result.totalCount) ||
      result.totalCount < 0) {
    throw new Error('The API returned an invalid news list.');
  }
  return { articles: result.articles, totalCount: result.totalCount };
}

export async function fetchNewsArticle(
  apiBaseUrl: string,
  slug: string,
  signal?: AbortSignal,
): Promise<NewsArticle> {
  const result = await requestNews(
    `${getApiBaseUrl(apiBaseUrl)}news/articles/${encodeURIComponent(slug)}`,
    signal,
    'This article is no longer available.',
  );
  if (!isArticle(result)) {
    throw new Error('The API returned an invalid news article.');
  }
  return result;
}

export function formatClubDate(value: string | null): string {
  if (!value) return '';
  return new Intl.DateTimeFormat('en-GB', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    timeZone: 'Europe/Dublin',
  }).format(new Date(value));
}
