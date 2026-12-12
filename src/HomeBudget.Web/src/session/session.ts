// Development sign-in: the API identifies the user by the X-User-Id header, so the client
// remembers the accounts used on this device. Replace with OpenID Connect together with the API.

export interface Account {
  id: string;
  displayName: string;
  email: string;
}

interface StoredSession {
  currentId: string | null;
  accounts: Account[];
}

const KEY = "homebudget.session";

export function loadSession(storage: Storage = localStorage): StoredSession {
  try {
    const raw = storage.getItem(KEY);
    const parsed = raw ? (JSON.parse(raw) as Partial<StoredSession>) : {};
    const accounts = Array.isArray(parsed.accounts) ? parsed.accounts.filter(isAccount) : [];
    const currentId = accounts.some((a) => a.id === parsed.currentId) ? parsed.currentId ?? null : null;
    return { currentId, accounts };
  } catch {
    return { currentId: null, accounts: [] };
  }
}

export function saveSession(session: StoredSession, storage: Storage = localStorage): void {
  storage.setItem(KEY, JSON.stringify(session));
}

/** Adds or refreshes an account and makes it current. */
export function signIn(session: StoredSession, account: Account): StoredSession {
  return {
    currentId: account.id,
    accounts: [account, ...session.accounts.filter((a) => a.id !== account.id)],
  };
}

export function signOut(session: StoredSession): StoredSession {
  return { ...session, currentId: null };
}

export function forget(session: StoredSession, id: string): StoredSession {
  return {
    currentId: session.currentId === id ? null : session.currentId,
    accounts: session.accounts.filter((a) => a.id !== id),
  };
}

function isAccount(value: unknown): value is Account {
  if (typeof value !== "object" || value === null) {
    return false;
  }
  const a = value as Record<string, unknown>;
  return typeof a.id === "string" && typeof a.displayName === "string" && typeof a.email === "string";
}
