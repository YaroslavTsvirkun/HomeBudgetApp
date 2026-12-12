import { useState } from "react";
import { useAudit, useMembers } from "../api/queries";
import { AuditEntityType, type AuditEntry } from "../api/types";
import { ActionButton, Badge, Card, DataTable, PageHeader, QueryState } from "../components/ui";
import { isEnumValue } from "../lib/enums";
import { auditActionLabels, formatDateTime } from "../lib/format";
import { useHousehold } from "../session/household";

const entityLabels: Record<AuditEntityType, string> = {
  [AuditEntityType.Household]: "Домогосподарство",
  [AuditEntityType.HouseholdMember]: "Учасник",
  [AuditEntityType.Category]: "Категорія",
  [AuditEntityType.Income]: "Дохід",
  [AuditEntityType.Expense]: "Витрата",
  [AuditEntityType.Transaction]: "Транзакція",
  [AuditEntityType.Budget]: "Бюджет",
  [AuditEntityType.RecurringTransaction]: "Регулярний платіж",
  [AuditEntityType.User]: "Користувач",
};

export function AuditPage() {
  const { household } = useHousehold();
  const [take, setTake] = useState(100);
  const [open, setOpen] = useState<string | null>(null);

  const audit = useAudit(household.id, take);
  const members = useMembers(household.id);

  const nameOf = (actorId: string | null) =>
    actorId ? members.data?.find((m) => m.userId === actorId)?.displayName ?? `${actorId.slice(0, 8)}…` : "Система";
  const invalid = audit.data?.filter((e) => !e.signatureValid).length ?? 0;

  return (
    <>
      <PageHeader title="Журнал аудиту" subtitle="Незмінна історія змін; кожен запис підписано ML-DSA-65 і перевіряється під час читання" />

      {audit.data ? (
        <div className={`alert ${invalid === 0 ? "alert-success" : "alert-error"}`}>
          {invalid === 0
            ? `Усі ${audit.data.length} показаних записів мають дійсний підпис.`
            : `Записів із недійсним підписом: ${invalid}. Журнал міг бути змінений поза застосунком.`}
        </div>
      ) : null}

      <Card>
        <QueryState query={audit} empty="Записів немає." />
        {audit.data && audit.data.length > 0 ? (
          <DataTable head={<><th>Час</th><th>Хто</th><th>Дія</th><th>Об’єкт</th><th>Підпис</th><th aria-label="Дії" /></>}>
            {audit.data.map((e) => (
              <AuditRow key={e.id} entry={e} actor={nameOf(e.actorId)} open={open === e.id} onToggle={() => setOpen(open === e.id ? null : e.id)} />
            ))}
          </DataTable>
        ) : null}
        {audit.data && audit.data.length >= take && take < 200 ? (
          <button className="btn btn-ghost" onClick={() => setTake(take + 100)}>Показати ще</button>
        ) : null}
      </Card>
    </>
  );
}

function AuditRow({ entry, actor, open, onToggle }: { entry: AuditEntry; actor: string; open: boolean; onToggle: () => void }) {
  return (
    <>
      <tr>
        <td>{formatDateTime(entry.occurredAtUtc)}</td>
        <td>{actor}</td>
        <td>{auditActionLabels[entry.action]}</td>
        <td>{isEnumValue(AuditEntityType, entry.entityType) ? entityLabels[entry.entityType] : entry.entityType} <small className="muted">{entry.entityId.slice(0, 8)}…</small></td>
        <td>{entry.signatureValid ? <Badge tone="good">✓ {entry.signatureAlgorithm}</Badge> : <Badge tone="bad">✗ недійсний</Badge>}</td>
        <td className="actions"><ActionButton onClick={onToggle}>{open ? "Сховати" : "Зміни"}</ActionButton></td>
      </tr>
      {open ? (
        <tr className="details">
          <td colSpan={6}><pre>{JSON.stringify(entry.changes, null, 2)}</pre></td>
        </tr>
      ) : null}
    </>
  );
}
