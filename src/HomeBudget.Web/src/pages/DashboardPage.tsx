import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router";
import { budgetsApi, reportsApi, transactionsApi } from "../api/endpoints";
import type { CategoryKind } from "../api/types";
import { TrendChart } from "../components/charts";
import { TransactionForm } from "../components/TransactionForm";
import { BudgetBar, Card, Empty, ErrorBox, Loading, Money, PageHeader, StateBadge } from "../components/ui";
import { formatDate, formatMonth, formatPercent } from "../lib/format";
import { monthOf, monthPeriod, today } from "../lib/period";
import { useHousehold } from "../session/household";

export function DashboardPage() {
  const { household, canWrite } = useHousehold();
  const [formKind, setFormKind] = useState<CategoryKind | null>(null);
  const month = monthOf(today());
  const period = monthPeriod(month);

  const summary = useQuery({
    queryKey: ["household", household.id, "summary", period.from, period.to],
    queryFn: () => reportsApi.summary(household.id, period.from, period.to),
  });
  const budgets = useQuery({
    queryKey: ["household", household.id, "budgets", month],
    queryFn: () => budgetsApi.status(household.id, month),
  });
  const trend = useQuery({
    queryKey: ["household", household.id, "trend", "default"],
    queryFn: () => reportsApi.trend(household.id),
  });
  const recent = useQuery({
    queryKey: ["household", household.id, "transactions", "recent"],
    queryFn: () => transactionsApi.list(household.id, { take: 8 }),
  });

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
            <button className="btn btn-income" onClick={() => setFormKind("Income")}>+ Дохід</button>
            <button className="btn btn-primary" onClick={() => setFormKind("Expense")}>+ Витрата</button>
          </>
        ) : null}
      />

      <ErrorBox error={summary.error} />
      <div className="kpis">
        <div className="kpi">
          <small>Доходи</small>
          <strong className="positive">{mainBalance ? <Money amount={mainBalance.incomes} currency={mainBalance.currency} /> : "—"}</strong>
        </div>
        <div className="kpi">
          <small>Витрати</small>
          <strong className="negative">{mainBalance ? <Money amount={mainBalance.expenses} currency={mainBalance.currency} /> : "—"}</strong>
        </div>
        <div className="kpi">
          <small>Баланс</small>
          <strong>{mainBalance ? <Money amount={mainBalance.balance} currency={mainBalance.currency} signed /> : "—"}</strong>
        </div>
        <div className="kpi">
          <small>Норма заощаджень</small>
          <strong>{formatPercent(mainBalance?.savingsRatePercent)}</strong>
        </div>
      </div>
      {balances.length > 1 ? (
        <p className="muted small">Інші валюти: {balances.filter((b) => b !== mainBalance).map((b) => `${b.currency} — баланс ${b.balance.toFixed(2)}`).join("; ")}</p>
      ) : null}

      <div className="grid-2">
        <Card title="Бюджети цього місяця" actions={<Link to="budgets" className="link">Усі бюджети →</Link>}>
          {budgets.isPending ? <Loading /> : null}
          <ErrorBox error={budgets.error} />
          {budgets.data && attention.length === 0 ? <Empty>Лімітів ще немає. {canWrite ? "Власник може встановити їх на сторінці «Бюджети»." : null}</Empty> : null}
          <ul className="budget-mini">
            {attention.map((b) => (
              <li key={b.budgetId}>
                <div className="budget-mini-head">
                  <span>{b.categoryName}</span>
                  <StateBadge state={b.state} />
                </div>
                <BudgetBar usedPercent={b.usedPercent} projectedPercent={(b.projectedSpent / b.limit) * 100} threshold={b.alertThresholdPercent} state={b.state} />
                <small className="muted">
                  <Money amount={b.spent} currency={b.currency} /> з <Money amount={b.limit} currency={b.currency} /> · прогноз <Money amount={b.projectedSpent} currency={b.currency} />
                </small>
              </li>
            ))}
          </ul>
        </Card>

        <Card title="Останні операції" actions={<Link to="transactions" className="link">Усі транзакції →</Link>}>
          {recent.isPending ? <Loading /> : null}
          <ErrorBox error={recent.error} />
          {recent.data?.length === 0 ? <Empty>Операцій ще немає.</Empty> : null}
          <ul className="recent">
            {recent.data?.map((t) => (
              <li key={t.id}>
                <span className="recent-date">{formatDate(t.occurredOn)}</span>
                <span className="recent-main">
                  {t.categoryName}
                  {t.counterparty ? <small className="muted"> · {t.counterparty}</small> : null}
                </span>
                <Money amount={t.kind === "Income" ? t.amount : -t.amount} currency={t.currency} signed />
              </li>
            ))}
          </ul>
        </Card>
      </div>

      <Card title={`Динаміка за 12 місяців${mainTrend ? `, ${mainTrend.currency}` : ""}`} actions={<Link to="reports" className="link">Звіти →</Link>}>
        {trend.isPending ? <Loading /> : null}
        <ErrorBox error={trend.error} />
        {mainTrend ? <TrendChart points={mainTrend.months} currency={mainTrend.currency} /> : trend.data ? <Empty>Даних для графіка ще немає.</Empty> : null}
      </Card>

      {formKind ? <TransactionForm household={household} initialKind={formKind} onClose={() => setFormKind(null)} /> : null}
    </>
  );
}
