import { useState } from "react";
import { Link } from "react-router";
import { useBudgetStatus, useSummary, useTransactions, useTrend } from "../api/queries";
import { CategoryKind } from "../api/types";
import { TrendChart } from "../components/charts";
import { KindMoney } from "../components/domain";
import { TransactionForm } from "../components/TransactionForm";
import { BudgetBar, Card, Empty, ErrorBox, Kpi, Money, Note, PageHeader, QueryState, StateBadge } from "../components/ui";
import { formatDate, formatMonth, formatPercent } from "../lib/format";
import { monthOf, monthPeriod, today } from "../lib/period";
import { useHousehold } from "../session/household";

const recentFilter = { take: 8 };

export function DashboardPage() {
  const { household, canWrite } = useHousehold();
  const [formKind, setFormKind] = useState<CategoryKind | null>(null);
  const month = monthOf(today());

  const summary = useSummary(household.id, monthPeriod(month));
  const budgets = useBudgetStatus(household.id, month);
  const trend = useTrend(household.id);
  const recent = useTransactions(household.id, recentFilter);

  const balances = summary.data?.balances ?? [];
  const mainBalance = balances.find((b) => b.currency === household.baseCurrency) ?? balances[0];
  const mainTrend = trend.data?.currencies.find((c) => c.currency === household.baseCurrency) ?? trend.data?.currencies[0];
  const attention = (budgets.data?.budgets ?? [])
    .slice()
    .sort((a, b) => b.usedPercent - a.usedPercent)
    .slice(0, 5);

  return (
    <>
      <PageHeader
        title={household.name}
        subtitle={`Огляд за ${formatMonth(month, true).toLowerCase()}`}
        actions={canWrite ? (
          <>
            <button className="btn btn-income" onClick={() => setFormKind(CategoryKind.Income)}>+ Дохід</button>
            <button className="btn btn-primary" onClick={() => setFormKind(CategoryKind.Expense)}>+ Витрата</button>
          </>
        ) : null}
      />

      <ErrorBox error={summary.error} />
      <div className="kpis">
        <Kpi label="Доходи" tone="positive">{mainBalance ? <Money amount={mainBalance.incomes} currency={mainBalance.currency} /> : "—"}</Kpi>
        <Kpi label="Витрати" tone="negative">{mainBalance ? <Money amount={mainBalance.expenses} currency={mainBalance.currency} /> : "—"}</Kpi>
        <Kpi label="Баланс">{mainBalance ? <Money amount={mainBalance.balance} currency={mainBalance.currency} signed /> : "—"}</Kpi>
        <Kpi label="Норма заощаджень">{formatPercent(mainBalance?.savingsRatePercent)}</Kpi>
      </div>
      {balances.length > 1 ? (
        <Note>Інші валюти: {balances.filter((b) => b !== mainBalance).map((b) => `${b.currency} — баланс ${b.balance.toFixed(2)}`).join("; ")}</Note>
      ) : null}

      <div className="grid-2">
        <Card title="Бюджети цього місяця" actions={<Link to="budgets" className="link">Усі бюджети →</Link>}>
          <QueryState
            query={budgets}
            isEmpty={(d) => d.budgets.length === 0}
            empty={<>Лімітів ще немає. {canWrite ? "Власник може встановити їх на сторінці «Бюджети»." : null}</>}
          />
          <ul className="budget-mini">
            {attention.map((b) => (
              <li key={b.budgetId}>
                <div className="budget-mini-head">
                  <span>{b.categoryName}</span>
                  <StateBadge state={b.state} />
                </div>
                <BudgetBar budget={b} />
                <small className="muted">
                  <Money amount={b.spent} currency={b.currency} /> з <Money amount={b.limit} currency={b.currency} /> · прогноз <Money amount={b.projectedSpent} currency={b.currency} />
                </small>
              </li>
            ))}
          </ul>
        </Card>

        <Card title="Останні операції" actions={<Link to="transactions" className="link">Усі транзакції →</Link>}>
          <QueryState query={recent} empty="Операцій ще немає." />
          <ul className="recent">
            {recent.data?.map((t) => (
              <li key={t.id}>
                <span className="recent-date">{formatDate(t.occurredOn)}</span>
                <span className="recent-main">
                  {t.categoryName}
                  {t.counterparty ? <small className="muted"> · {t.counterparty}</small> : null}
                </span>
                <KindMoney kind={t.kind} amount={t.amount} currency={t.currency} />
              </li>
            ))}
          </ul>
        </Card>
      </div>

      <Card title={`Динаміка за 12 місяців${mainTrend ? `, ${mainTrend.currency}` : ""}`} actions={<Link to="reports" className="link">Звіти →</Link>}>
        <QueryState query={trend} />
        {mainTrend ? <TrendChart points={mainTrend.months} currency={mainTrend.currency} /> : trend.data ? <Empty>Даних для графіка ще немає.</Empty> : null}
      </Card>

      {formKind ? <TransactionForm household={household} initialKind={formKind} onClose={() => setFormKind(null)} /> : null}
    </>
  );
}
