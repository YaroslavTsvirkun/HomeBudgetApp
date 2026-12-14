import { UserManager, WebStorageStateStore, type User } from "oidc-client-ts";

/** Користувач з погляду застосунку: лише токен доступу для API. */
export interface AuthUser {
  accessToken: string;
}

export interface SignInOptions {
  /** Адреса в застосунку, куди повернутися після входу. */
  returnTo: string;
  /** Відкрити в провайдері одразу форму реєстрації. */
  register?: boolean;
}

/**
 * Межа між застосунком і провайдером OpenID Connect. Компоненти й тести працюють з цим інтерфейсом,
 * тож справжній Keycloak потрібен лише в браузері, а в тестах його заміняє підробка.
 */
export interface AuthClient {
  /** Збережений і ще чинний користувач або null. */
  getUser(): Promise<AuthUser | null>;
  /** Перенаправляє на сторінку входу провайдера (Authorization Code + PKCE). */
  signIn(options: SignInOptions): Promise<void>;
  /** Обмінює код з адреси повернення на токени; повертає адресу, з якої почався вхід. */
  completeSignIn(): Promise<string>;
  /** Оновлює токен доступу за refresh-токеном; null, якщо сесія в провайдері завершилася. */
  renew(): Promise<AuthUser | null>;
  /** Завершує сесію в провайдері й повертає на сторінку входу. */
  signOut(): Promise<void>;
  /** Підписка на зміну користувача (автоматичне оновлення токена, вихід в іншій вкладці). */
  onUserChanged(listener: (user: AuthUser | null) => void): () => void;
}

export const callbackPath = "/auth/callback";

interface ReturnState {
  returnTo: string;
}

const isReturnState = (value: unknown): value is ReturnState =>
  typeof value === "object" && value !== null && typeof (value as Partial<ReturnState>).returnTo === "string";

// Без мережі прострочений вхід лишається: оновити токен однаково неможливо, а збережені дані віддає service worker.
// Щойно мережа з'явиться, перший запит отримає 401, клієнт оновить токен або поверне на сторінку входу.
const toAuthUser = (user: User | null, allowExpired = !navigator.onLine): AuthUser | null =>
  user && (allowExpired || !user.expired) ? { accessToken: user.access_token } : null;

/** Клієнт для Keycloak з oidc-client-ts. Токени живуть у sessionStorage: лише в цій вкладці й до її закриття. */
export function createOidcClient(authority: string, clientId: string, origin = window.location.origin): AuthClient {
  const manager = new UserManager({
    authority,
    client_id: clientId,
    redirect_uri: origin + callbackPath,
    post_logout_redirect_uri: origin + "/login",
    response_type: "code",
    scope: "openid profile email",
    // Оновлює токен доступу перед закінченням строку дії через refresh-токен, без перезавантаження сторінки.
    automaticSilentRenew: true,
    userStore: new WebStorageStateStore({ store: window.sessionStorage }),
  });

  // React у режимі StrictMode викликає ефекти двічі, а код авторизації одноразовий: обмінюємо його лише раз.
  let callback: Promise<string> | null = null;

  return {
    getUser: async () => toAuthUser(await manager.getUser()),
    signIn: ({ returnTo, register }) =>
      manager.signinRedirect({ state: { returnTo } satisfies ReturnState, prompt: register ? "create" : undefined }),
    completeSignIn: () => {
      callback ??= manager.signinRedirectCallback().then((user) => (isReturnState(user.state) ? user.state.returnTo : "/"));
      return callback;
    },
    renew: async () => {
      try {
        return toAuthUser(await manager.signinSilent());
      } catch {
        if (!navigator.onLine) {
          return toAuthUser(await manager.getUser(), true);
        }
        await manager.removeUser();
        return null;
      }
    },
    signOut: () => manager.signoutRedirect(),
    onUserChanged: (listener) => {
      const loaded = (user: User) => listener(toAuthUser(user));
      const unloaded = () => listener(null);
      manager.events.addUserLoaded(loaded);
      manager.events.addUserUnloaded(unloaded);
      manager.events.addUserSignedOut(unloaded);
      return () => {
        manager.events.removeUserLoaded(loaded);
        manager.events.removeUserUnloaded(unloaded);
        manager.events.removeUserSignedOut(unloaded);
      };
    },
  };
}
