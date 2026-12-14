import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Link, Navigate, useNavigate } from "react-router";
import { householdsApi } from "../api/endpoints";
import { useHouseholds, useInvalidate } from "../api/queries";
import { CurrencyInput, Form, SubmitButton } from "../components/forms";
import { Card, Field, Loading, PageHeader, QueryState } from "../components/ui";
import { roleLabels } from "../lib/format";
import { normalizeCurrency } from "../lib/input";
import { useSession, useSignOut } from "../session/SessionContext";
import { ThemeSwitch } from "../components/ThemeSwitch";

/** Точка входу після входу в систему: одразу відкриває єдине домогосподарство, інакше дає обрати чи створити його. */
export function HomeRedirect() {
  const households = useHouseholds();
  if (households.isPending) {
    return <Loading />;
  }
  const first = households.data?.[0];
  return households.data?.length === 1 && first ? <Navigate to={`/h/${first.id}`} replace /> : <Navigate to="/households" replace />;
}

export function HouseholdsPage() {
  const navigate = useNavigate();
  const invalidate = useInvalidate();
  const { account } = useSession();
  const signOut = useSignOut();
  const households = useHouseholds();
  const [name, setName] = useState("");
  const [currency, setCurrency] = useState("UAH");

  const create = useMutation({
    mutationFn: () => householdsApi.create(name.trim(), normalizeCurrency(currency)),
    onSuccess: async ({ id }) => {
      await invalidate.households();
      void navigate(`/h/${id}`);
    },
  });

  return (
    <div className="center-page wide">
      <PageHeader
        title="Домогосподарства"
        subtitle={`Ви увійшли як ${account?.displayName} (${account?.email})`}
        actions={<><ThemeSwitch /><button className="btn btn-ghost" onClick={signOut}>Вийти</button></>}
      />

      <div className="grid-2">
        <Card title="Мої домогосподарства">
          <QueryState query={households} empty="Ви ще не берете участі в жодному домогосподарстві. Створіть нове або попросіть власника додати вас за e-mail." />
          <ul className="household-list">
            {households.data?.map((x) => (
              <li key={x.id}>
                <Link to={`/h/${x.id}`}>
                  <strong>{x.name}</strong>
                  <span className="muted">{roleLabels[x.myRole]} · {x.memberCount} уч. · {x.baseCurrency}</span>
                </Link>
              </li>
            ))}
          </ul>
        </Card>

        <Card title="Нове домогосподарство">
          <Form onSubmit={() => create.mutate()} error={create.error} actions={<SubmitButton pending={create.isPending}>Створити</SubmitButton>}>
            <Field label="Назва">{(id) => <input id={id} value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} placeholder="Наприклад, Сім’я Коваленків" />}</Field>
            <Field label="Базова валюта" hint="Код ISO 4217; використовується за замовчуванням для операцій і лімітів.">
              {(id) => <CurrencyInput id={id} value={currency} onChange={setCurrency} />}
            </Field>
          </Form>
        </Card>
      </div>
    </div>
  );
}
