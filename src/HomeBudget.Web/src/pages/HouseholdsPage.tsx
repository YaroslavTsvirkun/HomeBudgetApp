import { useState, type FormEvent } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Link, Navigate, useNavigate } from "react-router";
import { householdsApi } from "../api/endpoints";
import { Card, ErrorBox, Field, Loading } from "../components/ui";
import { roleLabels } from "../lib/format";
import { useSession } from "../session/SessionContext";
import { queryKeys, useHouseholds } from "../session/household";

/** Entry point after sign-in: opens the only household directly, otherwise lets the user pick or create one. */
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
  const queryClient = useQueryClient();
  const { account, signOut } = useSession();
  const households = useHouseholds();
  const [name, setName] = useState("");
  const [currency, setCurrency] = useState("UAH");

  const create = useMutation({
    mutationFn: () => householdsApi.create(name.trim(), currency.trim().toUpperCase()),
    onSuccess: async ({ id }) => {
      await queryClient.invalidateQueries({ queryKey: queryKeys.households });
      navigate(`/h/${id}`);
    },
  });

  return (
    <div className="center-page wide">
      <div className="page-header">
        <div>
          <h1>Домогосподарства</h1>
          <p className="muted">Ви увійшли як {account?.displayName} ({account?.email})</p>
        </div>
        <button className="btn btn-ghost" onClick={() => { signOut(); navigate("/login"); }}>Вийти</button>
      </div>

      <div className="grid-2">
        <Card title="Мої домогосподарства">
          {households.isPending ? <Loading /> : null}
          <ErrorBox error={households.error} />
          {households.data?.length === 0 ? <p className="muted">Ви ще не берете участі в жодному домогосподарстві. Створіть нове або попросіть власника додати вас за e-mail.</p> : null}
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
          <form onSubmit={(e: FormEvent) => { e.preventDefault(); create.mutate(); }}>
            <Field label="Назва">{(id) => <input id={id} value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} placeholder="Наприклад, Сім’я Коваленків" />}</Field>
            <Field label="Базова валюта" hint="Код ISO 4217; використовується за замовчуванням для операцій і лімітів.">
              {(id) => <input id={id} value={currency} onChange={(e) => setCurrency(e.target.value)} required maxLength={3} minLength={3} />}
            </Field>
            <ErrorBox error={create.error} />
            <button className="btn btn-primary" type="submit" disabled={create.isPending}>Створити</button>
          </form>
        </Card>
      </div>
    </div>
  );
}
