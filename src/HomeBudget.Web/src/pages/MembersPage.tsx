import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { useNavigate } from "react-router";
import { householdsApi } from "../api/endpoints";
import { useInvalidate, useMembers } from "../api/queries";
import { HouseholdRole } from "../api/types";
import { EnumSelect, Form, SubmitButton } from "../components/forms";
import { useToasts } from "../components/Toasts";
import { Avatar, Card, ConfirmButton, DataTable, Field, Note, PageHeader, QueryState } from "../components/ui";
import { formatDate, roleLabels } from "../lib/format";
import { useAccount } from "../session/SessionContext";
import { useHousehold } from "../session/household";

const roles = [HouseholdRole.Owner, HouseholdRole.Member, HouseholdRole.Viewer] as const;

const roleHints: Record<HouseholdRole, string> = {
  [HouseholdRole.Owner]: "керує учасниками, категоріями та лімітами",
  [HouseholdRole.Member]: "вносить операції й веде власні регулярні платежі",
  [HouseholdRole.Viewer]: "лише переглядає дані та звіти",
};

export function MembersPage() {
  const { household, canManage } = useHousehold();
  const account = useAccount();
  const navigate = useNavigate();
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const [email, setEmail] = useState("");
  const [role, setRole] = useState<HouseholdRole>(HouseholdRole.Member);
  const [name, setName] = useState(household.name);

  const members = useMembers(household.id);

  // Ролі та назва показуються також у списку домогосподарств.
  const refresh = async () => {
    await invalidate.household(household.id);
    await invalidate.households();
  };
  const onError = toasts.failed("Не вдалося виконати дію");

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
    onSuccess: async () => { await invalidate.households(); toasts.show("info", "Ви вийшли з домогосподарства"); void navigate("/households"); },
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
        actions={<ConfirmButton className="btn" confirmText="Точно вийти?" onConfirm={() => leave.mutate()} disabled={leave.isPending}>Вийти з домогосподарства</ConfirmButton>}
      />

      <Card>
        <QueryState query={members} />
        {members.data ? (
          <DataTable head={<><th>Учасник</th><th>E-mail</th><th>Роль</th><th>Приєднався</th>{canManage ? <th aria-label="Дії" /> : null}</>}>
            {members.data.map((m) => (
              <tr key={m.userId}>
                <td><Avatar name={m.displayName} small /> {m.displayName}{m.userId === account.id ? <small className="muted"> (ви)</small> : null}</td>
                <td>{m.email}</td>
                <td>
                  {canManage ? (
                    <EnumSelect
                      value={m.role}
                      values={roles}
                      labels={roleLabels}
                      onChange={(newRole) => changeRole.mutate({ userId: m.userId, newRole })}
                      label={`Роль ${m.displayName}`}
                    />
                  ) : roleLabels[m.role]}
                </td>
                <td>{formatDate(m.joinedAtUtc)}</td>
                {canManage ? (
                  <td className="actions">
                    {m.userId !== account.id ? (
                      <ConfirmButton confirmText="Виключити?" onConfirm={() => remove.mutate(m.userId)} disabled={remove.isPending && remove.variables === m.userId}>Виключити</ConfirmButton>
                    ) : null}
                  </td>
                ) : null}
              </tr>
            ))}
          </DataTable>
        ) : null}
        <Note>У домогосподарстві завжди має залишатися хоча б один власник. Регулярні платежі учасника, що вийшов, призупиняються.</Note>
      </Card>

      {canManage ? (
        <div className="grid-2">
          <Card title="Додати учасника">
            <Form onSubmit={() => add.mutate()} error={add.error} actions={<SubmitButton pending={add.isPending}>Додати</SubmitButton>}>
              <Field label="E-mail зареєстрованого користувача">{(id) => <input id={id} type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />}</Field>
              <Field label="Роль" hint={roleHints[role]}>
                {(id) => <EnumSelect id={id} value={role} values={roles} labels={roleLabels} onChange={setRole} />}
              </Field>
            </Form>
          </Card>
          <Card title="Назва домогосподарства">
            <Form
              onSubmit={() => rename.mutate()}
              error={rename.error}
              actions={<SubmitButton pending={rename.isPending} disabled={name.trim() === household.name} secondary>Перейменувати</SubmitButton>}
            >
              <Field label="Назва">{(id) => <input id={id} value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} />}</Field>
            </Form>
          </Card>
        </div>
      ) : null}
    </>
  );
}
