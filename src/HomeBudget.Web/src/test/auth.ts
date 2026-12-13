import { vi } from "vitest";
import type { AuthClient, AuthUser } from "../auth/authClient";

/** Токен доступу, який приймає підроблений API (див. server.ts). */
export const testToken = "test-access-token";

/**
 * Підробка провайдера OpenID Connect: без перенаправлень у Keycloak, але з тим самим контрактом.
 * renew за замовчуванням не вдається, як після завершення сесії в провайдері.
 */
export function fakeAuthClient(initial: AuthUser | null) {
  let user = initial;
  const listeners = new Set<(user: AuthUser | null) => void>();
  return {
    getUser: vi.fn<AuthClient["getUser"]>(() => Promise.resolve(user)),
    signIn: vi.fn<AuthClient["signIn"]>(() => Promise.resolve()),
    completeSignIn: vi.fn<AuthClient["completeSignIn"]>(() => Promise.resolve("/")),
    renew: vi.fn<AuthClient["renew"]>(() => Promise.resolve(null)),
    signOut: vi.fn<AuthClient["signOut"]>(() => {
      user = null;
      return Promise.resolve();
    }),
    onUserChanged: (listener: (user: AuthUser | null) => void) => {
      listeners.add(listener);
      return () => void listeners.delete(listener);
    },
  } satisfies AuthClient;
}
