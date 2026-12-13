import { z } from "zod";
import { problemDetailsSchema, type ProblemDetail, type ProblemDetails } from "./types";
import { messageFor } from "../lib/errors";

/** Помилка, яку API повертає як problem details за RFC 9457, перекладена для користувача. */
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

  /** Рядки для користувача: загальне повідомлення, а за ним кожна помилка поля. */
  get lines(): string[] {
    return this.details.length > 0
      ? this.details.map((d) => messageFor(d.code, d.message))
      : [this.message];
  }
}

/** Звідки клієнт API бере токен доступу; надає модуль сесії. */
export interface TokenSource {
  /** Поточний токен доступу або null для анонімного відвідувача. */
  accessToken(): string | null;
  /** Оновлює токен після відповіді 401; false, якщо сесія завершилася й потрібен повторний вхід. */
  renew(): Promise<boolean>;
}

const anonymous: TokenSource = { accessToken: () => null, renew: () => Promise.resolve(false) };

let tokens: TokenSource = anonymous;

export function setTokenSource(source: TokenSource | null): void {
  tokens = source ?? anonymous;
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
}

/** Код помилки, коли відповідь не відповідає контракту, під який написано клієнт. */
export const contractViolationCode = "api.contract";

/** Приймає будь-яке тіло (або його відсутність) від ендпоінтів, що відповідають 204 No Content чи даними, які не використовуються. */
export const noContent = z.unknown().transform((): void => undefined);

async function request<S extends z.ZodType>(method: string, path: string, schema: S, options: RequestOptions = {}): Promise<z.output<S>> {
  const send = () => {
    const headers: Record<string, string> = { Accept: "application/json" };
    const token = tokens.accessToken();
    if (token) {
      headers.Authorization = `Bearer ${token}`;
    }
    if (options.body !== undefined) {
      headers["Content-Type"] = "application/json";
    }
    return fetch(buildUrl(path, options.query), {
      method,
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
    });
  };

  let response = await send();
  // Токен міг закінчитися між автоматичними оновленнями: оновлюємо його й повторюємо запит один раз.
  if (response.status === 401 && tokens.accessToken() !== null && (await tokens.renew())) {
    response = await send();
  }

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
  get: <S extends z.ZodType>(path: string, schema: S, query?: Query) => request("GET", path, schema, { query }),
  post: <S extends z.ZodType>(path: string, schema: S, body?: unknown) => request("POST", path, schema, { body }),
  put: (path: string, body: unknown) => request("PUT", path, noContent, { body }),
  delete: (path: string) => request("DELETE", path, noContent),
};
