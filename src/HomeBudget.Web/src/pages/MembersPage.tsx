import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "react-router";
import { householdsApi } from "../api/endpoints";
import type { HouseholdRole } from "../api/types";
import { useToasts } from "../components/Toasts";
import { Card, ConfirmButton, ErrorBox, Field, Loading, PageHeader } from "../components/ui";
import { formatDate, roleLabels } from "../lib/format";
import { useAccount } from "../session/SessionContext";
import { queryKeys, useHousehold } from "../session/household";

const roles: HouseholdRole[] = ["Owner", "Member", "Viewer"];

const roleHints: Record<HouseholdRole, string> = {
  Owner: "керує учасниками, категоріями та лімітами",
  Member: "вносить операції й веде власні регулярні платежі",
  Viewer: "лише переглядає дані та звіти",
};

export function MembersPage() {
  const { household, canManage } = useHousehold();
  const account = useAccount();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const [email, setEmail] = useState("");
  const [role, setRole] = useState<HouseholdRole>("Member");
  const [name, setName] = useState(household.name);

  const members = useQuery({
    queryKey: ["household", household.id, "members"],
    queryFn: () => householdsApi.members(household.id),
  });

  const refresh = async () => {
    await queryClient.invalidateQueries({ queryKey: ["household", household.id] });
    await queryClient.invalidateQueries({ queryKey: queryKeys.households });
  };
  const onError = (e: Error) => toasts.show("error", "Не вдалося виконати дію", e.message);

  const add = useMutation({
    mutationFn: () => householdsApi.addMember(household.id, email.trim(), role),
    onSuccess: async () => { await refresh(); setEmail(""); toasts.show("success", "Учасника додано"); },
  });
  const changeRole = useMutation({
    mutationFn: ({ userId, newRole }: { userId: string; newRole: HouseholdRole }) => householdsApi.changeRole(household.id, userId, newRole),
    onSuccess: async () => { await refresh(); toasts.show("success", "Роль змінено"); },
    onError,
  });
  const remove = useMutation({
    mutationFn: (userId: string) => householdsApi.removeMember(household.id, userId),
    onSuccess: async () => { await refresh(); toasts.show("info", "Учасника виключено", "Його регулярні платежі призупинено."); },
    onError,
  });
  const leave = useMutation({
    mutationFn: () => householdsApi.leave(household.id),
    onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: queryKeys.households }); toasts.show("info", "Ви вийшли з домогосподарства"); navigate("/households"); },
    onError,
  });
  const rename = useMutation({
    mutationFn: () => householdsApi.rename(household.id, name.trim()),
    onSuccess: async () => { await refresh(); toasts.show("success", "Назву змінено"); },
  });

  return (
    <>
      <PageHeader
        title="Учасники"
        subtitle="Хто веде цей бюджет і з якими правами"
        actions={<ConfirmButton className="btn" confirmText="Точно вийти?" onConfirm={() => leave.mutate()}>Вийти з домогосподарства</ConfirmButton>}
      />

      <Card>
        {members.isPending ? <Loading /> : null}
        <ErrorBox error={members.error} />
        {members.data ? (
          <table className="table">
            <thead>
              <tr><th>Учасник</th><th>E-mail</th><th>Роль</th><th>Приєднався</th>{canManage ? <th /> : null}</tr>
            </thead>
            <tbody>
              {members.data.map((m) => (
                <tr key={m.userId}>
                  <td><span className="avatar small">{m.displayName.slice(0, 1).toUpperCase()}</span> {m.displayName}{m.userId === account.id ? <small className="muted"> (ви)</small> : null}</td>
                  <td>{m.email}</td>
                  <td>
                    {canManage ? (
                      <select value={m.role} onChange={(e) => changeRole.mutate({ userId: m.userId, newRole: e.target.value as HouseholdRole })} aria-label={`Роль ${m.displayName}`}>
                        {roles.map((r) => <option key={r} value={r}>{roleLabels[r]}</option>)}
                      </select>
                    ) : roleLabels[m.role]}
                  </td>
                  <td>{formatDate(m.joinedAtUtc)}</td>
                  {canManage ? (
                    <td className="actions">
                      {m.userId !== account.id ? (
                        <ConfirmButton className="btn btn-ghost btn-small" confirmText="Виключити?" onConfirm={() => remove.mutate(m.userId)}>Виключити</ConfirmButton>
                      ) : null}
                    </td>
                  ) : null}
                </tr>
              ))}
            </tbody>
          </table>
        ) : null}
        <p className="muted small">У домогосподарстві завжди має залишатися хоча б один власник. Регулярні платежі учасника, що вийшов, призупиняються.</p>
      </Card>

      {canManage ? (
        <div className="grid-2">
          <Card title="Додати учасника">
            <form onSubmit={(e: FormEvent) => { e.preventDefault(); add.mutate(); }}>
              <Field label="E-mail зареєстрованого користувача">{(id) => <input id={id} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />}</Field>
              <Field label="Роль" hint={roleHints[role]}>
                {(id) => (
                  <select id={id} value={role} onChange={(e) => setRole(e.target.value as HouseholdRole)}>
                    {roles.map((r) => <option key={r} value={r}>{roleLabels[r]}</option>)}
                  </select>
                )}
              </Field>
              <ErrorBox error={add.error} />
              <button className="btn btn-primary" type="submit" disabled={add.isPending}>Додати</button>
            </form>
          </Card>
          <Card title="Назва домогосподарства">
            <form onSubmit={(e: FormEvent) => { e.preventDefault(); rename.mutate(); }}>
              <Field label="Назва">{(id) => <input id={id} value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} />}</Field>
              <ErrorBox error={rename.error} />
              <button className="btn" type="submit" disabled={rename.isPending || name.trim() === household.name}>Перейменувати</button>
            </form>
          </Card>
        </div>
      ) : null}
    </>
  );
}
