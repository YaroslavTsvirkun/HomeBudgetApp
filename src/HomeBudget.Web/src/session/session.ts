// Вхід для розробки: API визначає користувача за заголовком X-User-Id, тож клієнт
// пам'ятає акаунти, якими користувалися на цьому пристрої. Замінити на OpenID Connect разом з API.

import { z } from "zod";

const accountSchema = z.object({
  id: z.string(),
  displayName: z.string(),
  email: z.string(),
});
export type Account = z.infer<typeof accountSchema>;

interface StoredSession {
  currentId: string | null;
  accounts: Account[];
}

/** Сховище поза нашим контролем: пошкоджені акаунти відкидаються поодинці, а за будь-якої іншої проблеми сесія стає порожньою. */
const storedSessionSchema = z.object({
  currentId: z.string().nullable().catch(null),
  accounts: z.array(z.unknown()).catch([]),
});

const KEY = "homebudget.session";

export function loadSession(storage: Storage = localStorage): StoredSession {
  try {
    const raw = storage.getItem(KEY);
    const stored = storedSessionSchema.safeParse(raw ? JSON.parse(raw) : {});
    if (!stored.success) {
      return { currentId: null, accounts: [] };
    }
    const accounts = stored.data.accounts.flatMap((value) => {
      const account = accountSchema.safeParse(value);
      return account.success ? [account.data] : [];
    });
    const currentId = accounts.some((a) => a.id === stored.data.currentId) ? stored.data.currentId : null;
    return { currentId, accounts };
  } catch {
    return { currentId: null, accounts: [] };
  }
}

export function saveSession(session: StoredSession, storage: Storage = localStorage): void {
  storage.setItem(KEY, JSON.stringify(session));
}

/** Додає або оновлює акаунт і робить його поточним. */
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
