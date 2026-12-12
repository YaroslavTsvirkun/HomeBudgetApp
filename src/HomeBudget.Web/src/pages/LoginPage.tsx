import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { useNavigate } from "react-router";
import { usersApi } from "../api/endpoints";
import { Form, SubmitButton } from "../components/forms";
import { Avatar, Card, ErrorBox, Field } from "../components/ui";
import { useSession } from "../session/SessionContext";
import type { Account } from "../session/session";

export function LoginPage() {
  const navigate = useNavigate();
  const { accounts, signIn, forget } = useSession();
  const [displayName, setDisplayName] = useState("");
  const [email, setEmail] = useState("");
  const [userId, setUserId] = useState("");

  const enter = (account: Account) => {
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
          <Card title="Продовжити як">
            <ul className="account-list">
              {accounts.map((a) => (
                <li key={a.id}>
                  <button className="account" onClick={() => continueAs.mutate(a.id)} disabled={continueAs.isPending}>
                    <Avatar name={a.displayName} />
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
          </Card>
        ) : null}

        <Card title="Реєстрація">
          <Form onSubmit={() => register.mutate()} error={register.error} actions={<SubmitButton pending={register.isPending}>Зареєструватися</SubmitButton>}>
            <Field label="Ім’я">{(id) => <input id={id} value={displayName} onChange={(e) => setDisplayName(e.target.value)} required maxLength={100} autoComplete="name" />}</Field>
            <Field label="E-mail">{(id) => <input id={id} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="email" />}</Field>
          </Form>
        </Card>

        <Card title="Вхід за ідентифікатором">
          <Form onSubmit={() => byId.mutate()} error={byId.error} actions={<SubmitButton pending={byId.isPending} secondary>Увійти</SubmitButton>}>
            <Field label="Ідентифікатор користувача" hint="Режим розробки: API довіряє заголовку X-User-Id.">
              {(id) => <input id={id} value={userId} onChange={(e) => setUserId(e.target.value)} required pattern="[0-9a-fA-F-]{36}" placeholder="00000000-0000-0000-0000-000000000000" />}
            </Field>
          </Form>
        </Card>
      </div>
    </div>
  );
}
