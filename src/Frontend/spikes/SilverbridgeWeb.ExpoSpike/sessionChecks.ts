import type { useAuth } from '@clerk/expo';

type GetToken = ReturnType<typeof useAuth>['getToken'];

export async function fetchProtectedPermissions(
  apiBaseUrl: string,
  getToken: GetToken,
  forceFreshToken = false,
): Promise<string[]> {
  const baseUrl = getApiBaseUrl(apiBaseUrl);
  const token = await getToken(forceFreshToken ? { skipCache: true } : undefined);

  if (!token) {
    throw new Error('Clerk did not return a session token. Sign in again.');
  }

  const response = await fetch(`${baseUrl}users/permissions`, {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  if (!response.ok) {
    throw new Error(`Protected API request failed with HTTP ${response.status}.`);
  }

  const result: unknown = await response.json();

  if (
    typeof result !== 'object' ||
    result === null ||
    !('permissions' in result) ||
    !Array.isArray(result.permissions) ||
    !result.permissions.every((permission: unknown) => typeof permission === 'string')
  ) {
    throw new Error('The API response did not contain a valid permissions collection.');
  }

  return result.permissions;
}

export function getApiBaseUrl(value: string): string {
  const normalizedValue = `${value.trim().replace(/\/+$/, '')}/`;

  let url: URL;
  try {
    url = new URL(normalizedValue);
  } catch {
    throw new Error('Enter an absolute HTTP or HTTPS API base URL.');
  }

  if (url.protocol !== 'http:' && url.protocol !== 'https:') {
    throw new Error('Enter an absolute HTTP or HTTPS API base URL.');
  }

  return normalizedValue;
}
