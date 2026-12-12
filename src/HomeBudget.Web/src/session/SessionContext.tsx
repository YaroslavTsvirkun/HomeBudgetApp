import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "react-router";
import { setUserIdProvider } from "../api/client";
import { forget, loadSession, saveSession, signIn, signOut, type Account } from "./session";

interface SessionValue {
  account: Account | null;
  accounts: Account[];
  signIn: (account: Account) => void;
  signOut: () => void;
  forget: (id: string) => void;
}

const SessionContext = createContext<SessionValue | null>(null);

// Клієнт API читає поточного користувача під час кожного запиту. Провайдер реєструється один раз, поза рендером:
// значення береться зі збереженої сесії й змінюється лише разом із нею, у функції update нижче.
let currentUserId = loadSession().currentId;
setUserIdProvider(() => currentUserId);

export function SessionProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [session, setSession] = useState(() => loadSession());

  const update = useCallback(
    (next: ReturnType<typeof loadSession>) => {
      saveSession(next);
      currentUserId = next.currentId;
      queryClient.clear();
      setSession(next);
    },
    [queryClient],
  );

  const value = useMemo<SessionValue>(
    () => ({
      account: session.accounts.find((a) => a.id === session.currentId) ?? null,
      accounts: session.accounts,
      signIn: (account) => update(signIn(session, account)),
      signOut: () => update(signOut(session)),
      forget: (id) => update(forget(session, id)),
    }),
    [session, update],
  );

  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

export function useSession(): SessionValue {
  const value = useContext(SessionContext);
  if (!value) {
    throw new Error("useSession must be used inside SessionProvider.");
  }
  return value;
}

/** Signs out and returns to the sign-in page. */
export function useSignOut(): () => void {
  const { signOut } = useSession();
  const navigate = useNavigate();
  return () => {
    signOut();
    navigate("/login");
  };
}

/** The signed-in account; only for pages rendered behind the sign-in guard. */
export function useAccount(): Account {
  const { account } = useSession();
  if (!account) {
    throw new Error("No signed-in account.");
  }
  return account;
}
