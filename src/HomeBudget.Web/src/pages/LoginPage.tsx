import { useState, type FormEvent } from "react";
import { useMutation } from "@tanstack/react-query";
import { useNavigate } from "react-router";
import { usersApi } from "../api/endpoints";
import { ErrorBox, Field } from "../components/ui";
import { useSession } from "../session/SessionContext";

export function LoginPage() {
  const navigate = useNavigate();
  const { accounts, signIn, forget } = useSession();
  const [displayName, setDisplayName] = useState("");
  const [email, setEmail] = useState("");
  const [userId, setUserId] = useState("");

  const enter = (account: { id: string; displayName: string; email: string }) => {
    signIn(account);
    navigate("/");
  };

  const register = useMutation({
    mutationFn: async () => {
      const { id } = await usersApi.register(displayName.trim(), email.trim());
      return usersApi.me(id);
    },
    onSuccess: (me) => enter(me),
  });

  const byId = useMutation({
    mutationFn: () => usersApi.me(userId.trim()),
    onSuccess: (me) => enter(me),
  });

  const continueAs = useMutation({
    mutationFn: (id: string) => usersApi.me(id),
    onSuccess: (me) => enter(me),
  });

  return (
    <div className="login-page">
      <div className="login-intro">
        <img src="/favicon.svg" alt="" width={56} height={56} />
        <h1>Домашній бюджет</h1>
        <p>Спільний облік доходів і витрат родини: бюджети з прогнозом, регулярні платежі, звіти та журнал змін із постквантовими підписами.</p>
      </div>

      <div className="login-panels">
        {accounts.length > 0 ? (
          <section className="card">
            <h2>Продовжити як</h2>
            <ul className="account-list">
              {accounts.map((a) => (
                <li key={a.id}>
                  <button className="account" onClick={() => continueAs.mutate(a.id)} disabled={continueAs.isPending}>
                    <span className="avatar">{a.displayName.slice(0, 1).toUpperCase()}</span>
                    <span>
                      <strong>{a.displayName}</strong>
                      <small className="muted">{a.email}</small>
                    </span>
                  </button>
                  <button className="icon-button" title="Забути на цьому пристрої" onClick={() => forget(a.id)}>×</button>
                </li>
              ))}
            </ul>
            <ErrorBox error={continueAs.error} />
          </section>
        ) : null}

        <section className="card">
          <h2>Реєстрація</h2>
          <form
            onSubmit={(e: FormEvent) => {
              e.preventDefault();
              register.mutate();
            }}
          >
            <Field label="Ім’я">{(id) => <input id={id} value={displayName} onChange={(e) => setDisplayName(e.target.value)} required maxLength={100} autoComplete="name" />}</Field>
            <Field label="E-mail">{(id) => <input id={id} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="email" />}</Field>
            <ErrorBox error={register.error} />
            <button className="btn btn-primary" type="submit" disabled={register.isPending}>Зареєструватися</button>
          </form>
        </section>

        <section className="card">
          <h2>Вхід за ідентифікатором</h2>
          <form
            onSubmit={(e: FormEvent) => {
              e.preventDefault();
              byId.mutate();
            }}
          >
            <Field label="Ідентифікатор користувача" hint="Режим розробки: API довіряє заголовку X-User-Id.">
              {(id) => <input id={id} value={userId} onChange={(e) => setUserId(e.target.value)} required pattern="[0-9a-fA-F-]{36}" placeholder="00000000-0000-0000-0000-000000000000" />}
            </Field>
            <ErrorBox error={byId.error} />
            <button className="btn" type="submit" disabled={byId.isPending}>Увійти</button>
          </form>
        </section>
      </div>
    </div>
  );
}
