import { useState } from "react";
import { useLocation } from "react-router";
import { Card, ErrorBox } from "../components/ui";
import { useSession } from "../session/SessionContext";

/** Адреса, з якої відвідувача перенаправили на вхід (див. RequireAccount). */
export interface LoginLocationState {
  from?: string;
}

/** Стан навігації приходить з історії браузера, тож його форму перевіряємо, а не припускаємо. */
function returnPath(state: unknown): string {
  return typeof state === "object" && state !== null && "from" in state && typeof state.from === "string" ? state.from : "/";
}

export function LoginPage() {
  const session = useSession();
  const location = useLocation();
  const returnTo = returnPath(location.state);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<unknown>(null);

  const go = (register: boolean) => {
    setPending(true);
    setError(null);
    session.signIn(returnTo, register).catch((e: unknown) => {
      setError(e);
      setPending(false);
    });
  };

  return (
    <div className="login-page">
      <div className="login-intro">
        <img src="/favicon.svg" alt="" width={56} height={56} />
        <h1>Домашній бюджет</h1>
        <p>Спільний облік доходів і витрат родини: бюджети з прогнозом, регулярні платежі, звіти та журнал змін із постквантовими підписами.</p>
      </div>

      <div className="login-panels">
        <Card title="Вхід">
          <p className="muted">Вхід і реєстрація відбуваються на сторінці сервера автентифікації; пароль застосунок не бачить.</p>
          <div className="login-actions">
            <button className="btn btn-primary" onClick={() => go(false)} disabled={pending}>Увійти</button>
            <button className="btn" onClick={() => go(true)} disabled={pending}>Створити обліковий запис</button>
          </div>
          <ErrorBox error={error} />
        </Card>
      </div>
    </div>
  );
}
