import type { ProblemDetail, ProblemDetails } from "./types";
import { messageFor } from "../lib/errors";

/** Failure returned by the API as RFC 9457 problem details, translated for the user. */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly details: ProblemDetail[];

  constructor(status: number, problem: ProblemDetails) {
    const code = problem.title ?? `http.${status}`;
    super(messageFor(code, problem.detail));
    this.name = "ApiError";
    this.status = status;
    this.code = code;
    this.details = problem.errors ?? [];
  }

  /** Human readable lines: the summary followed by every field error. */
  get lines(): string[] {
    return this.details.length > 0
      ? this.details.map((d) => messageFor(d.code, d.message))
      : [this.message];
  }
}

export type UserIdProvider = () => string | null;

let currentUserId: UserIdProvider = () => null;

/** The development API trusts the X-User-Id header; the session module supplies it. */
export function setUserIdProvider(provider: UserIdProvider): void {
  currentUserId = provider;
}

type Query = Record<string, string | number | boolean | null | undefined>;

export function buildUrl(path: string, query?: Query): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== null && value !== "") {
      params.set(key, String(value));
    }
  }
  const search = params.toString();
  return `/api${path}${search ? `?${search}` : ""}`;
}

async function request<T>(method: string, path: string, options: { query?: Query; body?: unknown; userId?: string } = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: "application/json" };
  const userId = options.userId ?? currentUserId();
  if (userId) {
    headers["X-User-Id"] = userId;
  }
  if (options.body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  const response = await fetch(buildUrl(path, options.query), {
    method,
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  });

  if (!response.ok) {
    const problem = await readProblem(response);
    throw new ApiError(response.status, problem);
  }

  if (response.status === 204) {
    return undefined as T;
  }
  const text = await response.text();
  return (text ? JSON.parse(text) : undefined) as T;
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    const text = await response.text();
    return text ? (JSON.parse(text) as ProblemDetails) : {};
  } catch {
    return {};
  }
}

export const http = {
  get: <T>(path: string, query?: Query, userId?: string) => request<T>("GET", path, { query, userId }),
  post: <T>(path: string, body?: unknown, userId?: string) => request<T>("POST", path, { body, userId }),
  put: <T>(path: string, body: unknown) => request<T>("PUT", path, { body }),
  delete: <T>(path: string) => request<T>("DELETE", path),
};
