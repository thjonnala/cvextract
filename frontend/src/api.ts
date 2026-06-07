import type { AnalyzeResult, JobDescription, RoleSummary } from './types';

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5218').replace(/\/$/, '');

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

export async function getRoles(signal?: AbortSignal): Promise<RoleSummary[]> {
  const response = await fetch(`${API_BASE_URL}/api/job-descriptions`, { signal });
  if (!response.ok) await parseError(response);
  return response.json();
}

export async function getJobDescription(roleKey: string, signal?: AbortSignal): Promise<JobDescription> {
  const response = await fetch(`${API_BASE_URL}/api/job-descriptions/${encodeURIComponent(roleKey)}`, { signal });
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

  const response = await fetch(`${API_BASE_URL}/api/resume/analyze`, {
    method: 'POST',
    body: form,
    signal,
  });
  if (!response.ok) await parseError(response);
  return response.json();
}
