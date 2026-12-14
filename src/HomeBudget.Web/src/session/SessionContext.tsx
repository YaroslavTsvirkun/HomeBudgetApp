import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { setTokenSource } from "../api/client";
import { usersApi } from "../api/endpoints";
import type { CurrentUser } from "../api/types";
import type { AuthClient, AuthUser } from "../auth/authClient";
import { claimOfflineData, clearOfflineData } from "../lib/offline";

/** loading — перевіряємо збережену сесію; anonymous — потрібен вхід; error — провайдер упустив, а API відмовив. */
export type SessionStatus = "loading" | "anonymous" | "authenticated" | "error";

interface SessionValue {
  status: SessionStatus;
  /** Профіль користувача з API (GET /users/me); перший запит створює локальний запис. */
  account: CurrentUser | null;
  error: unknown;
  signIn: (returnTo: string, register?: boolean) => Promise<void>;
  completeSignIn: () => Promise<string>;
  signOut: () => Promise<void>;
}

const SessionContext = createContext<SessionValue | null>(null);

export function SessionProvider({ client, children }: { client: AuthClient; children: ReactNode }) {
  const queryClient = useQueryClient();
  const [user, setUser] = useState<AuthUser | null>(null);
  const [ready, setReady] = useState(false);
  const userRef = useRef<AuthUser | null>(null);

  const changeUser = useCallback((next: AuthUser | null) => {
    userRef.current = next;
    setUser(next);
  }, []);

  useEffect(() => {
    // Клієнт API читає токен під час кожного запиту з ref, а не зі стану, щоб завжди брати найсвіжіший.
    setTokenSource({
      accessToken: () => userRef.current?.accessToken ?? null,
      renew: async () => {
        const renewed = await client.renew();
        changeUser(renewed);
        return renewed !== null;
      },
    });
    const unsubscribe = client.onUserChanged(changeUser);
    let active = true;
    void client.getUser().then((stored) => {
      if (active) {
        changeUser(stored);
        setReady(true);
      }
    });
    return () => {
      active = false;
      unsubscribe();
      setTokenSource(null);
    };
  }, [client, changeUser]);

  const signedIn = user !== null;
  const me = useQuery({ queryKey: ["me", signedIn], queryFn: usersApi.me, enabled: signedIn, staleTime: Infinity });

  // Збережені для роботи без мережі відповіді API належать одному користувачеві: інший вхід у цьому браузері їх видаляє.
  const accountId = me.data?.id;
  useEffect(() => {
    if (accountId) {
      void claimOfflineData(accountId);
    }
  }, [accountId]);

  const value = useMemo<SessionValue>(() => {
    let status: SessionStatus = "authenticated";
    if (!ready || (signedIn && me.isPending)) {
      status = "loading";
    } else if (!signedIn) {
      status = "anonymous";
    } else if (me.isError) {
      status = "error";
    }
    return {
      status,
      account: signedIn ? (me.data ?? null) : null,
      error: me.error,
      signIn: (returnTo, register) => client.signIn({ returnTo, register }),
      completeSignIn: async () => {
        const returnTo = await client.completeSignIn();
        changeUser(await client.getUser());
        return returnTo;
      },
      signOut: async () => {
        changeUser(null);
        queryClient.clear();
        await clearOfflineData();
        await client.signOut();
      },
    };
  }, [ready, signedIn, me.isPending, me.isError, me.data, me.error, client, changeUser, queryClient]);

  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

export function useSession(): SessionValue {
  const value = useContext(SessionContext);
  if (!value) {
    throw new Error("useSession must be used inside SessionProvider.");
  }
  return value;
}

/** Виходить і з застосунку, і з сесії в Keycloak. */
export function useSignOut(): () => void {
  const session = useSession();
  return () => void session.signOut();
}

/** Поточний акаунт; лише для сторінок, захищених перевіркою входу. */
export function useAccount(): CurrentUser {
  const { account } = useSession();
  if (!account) {
    throw new Error("No signed-in account.");
  }
  return account;
}
