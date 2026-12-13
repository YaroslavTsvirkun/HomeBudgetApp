/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Адреса реалму Keycloak; під Aspire обчислюється у vite.config.ts з адреси ресурсу keycloak. */
  readonly VITE_OIDC_AUTHORITY: string;
  readonly VITE_OIDC_CLIENT_ID: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
