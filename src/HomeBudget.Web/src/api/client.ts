import { z } from "zod";
import { problemDetailsSchema, type ProblemDetail, type ProblemDetails } from "./types";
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

interface RequestOptions {
  query?: Query;
  body?: unknown;
  userId?: string;
}

/** Problem code reported when a response does not match the contract the client was built for. */
export const contractViolationCode = "api.contract";

/** Accepts any body (or none) of the endpoints that answer 204 No Content or an unused payload. */
export const noContent = z.unknown().transform((): void => undefined);

async function request<S extends z.ZodType>(method: string, path: string, schema: S, options: RequestOptions = {}): Promise<z.output<S>> {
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
    throw new ApiError(response.status, await readProblem(response));
  }

  const text = response.status === 204 ? "" : await response.text();
  const result = schema.safeParse(text ? parseJson(text) : undefined);
  if (!result.success) {
    console.error(`Unexpected response of ${method} ${path}`, result.error.issues);
    throw new ApiError(response.status, { title: contractViolationCode });
  }
  return result.data;
}

function parseJson(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return undefined;
  }
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    const result = problemDetailsSchema.safeParse(parseJson(await response.text()));
    return result.success ? result.data : {};
  } catch {
    return {};
  }
}

export const http = {
  get: <S extends z.ZodType>(path: string, schema: S, query?: Query, userId?: string) => request("GET", path, schema, { query, userId }),
  post: <S extends z.ZodType>(path: string, schema: S, body?: unknown, userId?: string) => request("POST", path, schema, { body, userId }),
  put: (path: string, body: unknown) => request("PUT", path, noContent, { body }),
  delete: (path: string) => request("DELETE", path, noContent),
};
