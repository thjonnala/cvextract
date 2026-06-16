import type { AnalyzeResult, JobDescription, RoleSummary } from './types';

// Base includes the app prefix on the consolidated API (e.g. .../api/cv). Locally,
// point at the consolidated thiru-apps-api (default :5080) under the same prefix.
const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5080/api/cv').replace(/\/$/, '');

/** Error carrying the server-provided message so the UI can show something useful. */
export class ApiRequestError extends Error {
  readonly status: number;
  readonly detail?: string | null;

  constructor(message: string, status: number, detail?: string | null) {
    super(message);
    this.name = 'ApiRequestError';
    this.status = status;
    this.detail = detail;
  }
}

async function parseError(response: Response): Promise<never> {
  let message = `Request failed (${response.status}).`;
  let detail: string | null | undefined;
  try {
    const body = await response.json();
    if (body?.message) message = body.message;
    detail = body?.detail;
  } catch {
    // Non-JSON error body; keep the default message.
  }
  throw new ApiRequestError(message, response.status, detail);
}

const delay = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

/**
 * GET with retry/backoff. The API runs on a Free App Service plan (no Always On),
 * so the first request after idle triggers a cold start that can briefly fail or
 * 5xx. We retry transient failures so the UI loads without a manual refresh.
 */
async function getWithRetry(url: string, signal?: AbortSignal): Promise<Response> {
  // ~2+3+5+8+12+15s of backoff covers a typical cold start.
  const backoffs = [2000, 3000, 5000, 8000, 12000, 15000];
  let lastError: unknown;
  for (let attempt = 0; attempt <= backoffs.length; attempt++) {
    try {
      const response = await fetch(url, { signal });
      // 5xx during a cold start is retryable; 4xx is not.
      if (response.status >= 500 && attempt < backoffs.length) {
        await delay(backoffs[attempt]);
        continue;
      }
      return response;
    } catch (error) {
      if (signal?.aborted) throw error; // intentional cancellation — don't retry
      lastError = error;
      if (attempt < backoffs.length) {
        await delay(backoffs[attempt]);
        continue;
      }
      throw error;
    }
  }
  throw lastError;
}

export async function getRoles(signal?: AbortSignal): Promise<RoleSummary[]> {
  const response = await getWithRetry(`${API_BASE_URL}/job-descriptions`, signal);
  if (!response.ok) await parseError(response);
  return response.json();
}

export async function getJobDescription(roleKey: string, signal?: AbortSignal): Promise<JobDescription> {
  const response = await getWithRetry(
    `${API_BASE_URL}/job-descriptions/${encodeURIComponent(roleKey)}`,
    signal,
  );
  if (!response.ok) await parseError(response);
  return response.json();
}

export async function analyzeResume(
  roleKey: string,
  file: File,
  signal?: AbortSignal,
): Promise<AnalyzeResult> {
  const form = new FormData();
  form.append('roleKey', roleKey);
  form.append('file', file);

  const response = await fetch(`${API_BASE_URL}/resume/analyze`, {
    method: 'POST',
    body: form,
    signal,
  });
  if (!response.ok) await parseError(response);
  return response.json();
}
