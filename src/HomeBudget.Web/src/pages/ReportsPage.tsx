import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { reportsApi } from "../api/endpoints";
import type { CategoryKind } from "../api/types";
import { ShareChart, TrendChart, palette } from "../components/charts";
import { Card, Empty, ErrorBox, Field, Loading, Money, PageHeader, Segmented } from "../components/ui";
import { formatDate, formatMonth, formatPercent } from "../lib/format";
import { addMonths, monthOf, monthPeriod, presetLabels, presetPeriod, today, type PresetKey } from "../lib/period";
import { useHousehold } from "../session/household";

type TrendRange = "6" | "12" | "24" | "36";

export function ReportsPage() {
  const { household } = useHousehold();
  const [range, setRange] = useState<TrendRange>("12");
  const [preset, setPreset] = useState<PresetKey | "custom">("thisMonth");
  const [period, setPeriod] = useState(() => presetPeriod("thisMonth"));
  const [kind, setKind] = useState<CategoryKind>("Expense");

  const currentMonth = monthOf(today());
  const trendFrom = monthPeriod(addMonths(currentMonth, -(Number(range) - 1))).from;
  const trendTo = monthPeriod(currentMonth).to;

  const trend = useQuery({
    queryKey: ["household", household.id, "trend", trendFrom, trendTo],
    queryFn: () => reportsApi.trend(household.id, trendFrom, trendTo),
  });
  const summary = useQuery({
    queryKey: ["household", household.id, "summary", period.from, period.to],
    queryFn: () => reportsApi.summary(household.id, period.from, period.to),
  });
  const breakdown = useQuery({
    queryKey: ["household", household.id, "categories-report", period.from, period.to, kind],
    queryFn: () => reportsApi.categories(household.id, period.from, period.to, kind),
  });

  return (
    <>
      <PageHeader title="Звіти" subtitle="Динаміка доходів і витрат, підсумки та структура за категоріями" />

      <Card
        title="Помісячна динаміка"
        actions={<Segmented value={range} options={(["6", "12", "24", "36"] as TrendRange[]).map((r) => ({ value: r, label: `${r} міс.` }))} onChange={setRange} />}
      >
        {trend.isPending ? <Loading /> : null}
        <ErrorBox error={trend.error} />
        {trend.data?.currencies.length === 0 ? <Empty>За цей період операцій немає.</Empty> : null}
        {trend.data?.currencies.map((c) => (
          <div key={c.currency} className="trend-block">
            <div className="trend-meta">
              <strong>{c.currency}</strong>
              <span className="muted">
                {formatMonth(trend.data.fromMonth)} — {formatMonth(trend.data.toMonth)} · у середньому за місяць доходи <Money amount={c.averageMonthlyIncome} currency={c.currency} />, витрати <Money amount={c.averageMonthlyExpense} currency={c.currency} />
              </span>
            </div>
            <TrendChart points={c.months} currency={c.currency} height={300} />
          </div>
        ))}
      </Card>

      <Card>
        <div className="filters">
          <Segmented
            value={preset}
            options={[...(Object.keys(presetLabels) as PresetKey[]).map((k) => ({ value: k, label: presetLabels[k] })), { value: "custom" as const, label: "Період…" }]}
            onChange={(p) => { setPreset(p); if (p !== "custom") setPeriod(presetPeriod(p)); }}
          />
          {preset === "custom" ? (
            <div className="row compact">
              <Field label="З">{(id) => <input id={id} type="date" value={period.from} onChange={(e) => setPeriod({ ...period, from: e.target.value })} />}</Field>
              <Field label="По">{(id) => <input id={id} type="date" value={period.to} onChange={(e) => setPeriod({ ...period, to: e.target.value })} />}</Field>
            </div>
          ) : null}
        </div>
      </Card>

      <Card title={`Підсумки за ${formatDate(period.from)} — ${formatDate(period.to)}`}>
        {summary.isPending ? <Loading /> : null}
        <ErrorBox error={summary.error} />
        {summary.data?.balances.length === 0 ? <Empty>За період операцій немає.</Empty> : null}
        {summary.data && summary.data.balances.length > 0 ? (
          <table className="table">
            <thead>
              <tr><th>Валюта</th><th className="num">Доходи</th><th className="num">Витрати</th><th className="num">Баланс</th><th className="num">Норма заощаджень</th></tr>
            </thead>
            <tbody>
              {summary.data.balances.map((b) => (
                <tr key={b.currency}>
                  <td>{b.currency}</td>
                  <td className="num positive"><Money amount={b.incomes} currency={b.currency} /></td>
                  <td className="num negative"><Money amount={b.expenses} currency={b.currency} /></td>
                  <td className="num"><Money amount={b.balance} currency={b.currency} signed /></td>
                  <td className="num">{formatPercent(b.savingsRatePercent)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : null}
      </Card>

      <Card
        title="Структура за категоріями"
        actions={<Segmented value={kind} options={[{ value: "Expense", label: "Витрати" }, { value: "Income", label: "Доходи" }]} onChange={setKind} />}
      >
        {breakdown.isPending ? <Loading /> : null}
        <ErrorBox error={breakdown.error} />
        {breakdown.data?.currencies.length === 0 ? <Empty>За період немає {kind === "Expense" ? "витрат" : "доходів"}.</Empty> : null}
        {breakdown.data?.currencies.map((c) => (
          <div key={c.currency} className="breakdown">
            <ShareChart shares={c.categories} total={c.total} currency={c.currency} />
            <div>
              <p className="muted small">
                Порівняння з {formatDate(breakdown.data.previousFrom)} — {formatDate(breakdown.data.previousTo)}: було <Money amount={c.previousTotal} currency={c.currency} />,
                зміна <strong>{formatPercent(c.changePercent)}</strong>; у середньому <Money amount={c.averagePerDay} currency={c.currency} /> на день.
              </p>
              <table className="table">
                <thead>
                  <tr><th>Категорія</th><th className="num">Сума</th><th className="num">Частка</th><th className="num">Попередній період</th><th className="num">Зміна</th></tr>
                </thead>
                <tbody>
                  {c.categories.map((s, i) => (
                    <tr key={s.categoryId}>
                      <td><span className="swatch" style={{ background: palette[Math.min(i, 8) % palette.length] }} />{s.parentName ? <span className="muted">{s.parentName} / </span> : null}{s.categoryName}</td>
                      <td className="num"><Money amount={s.amount} currency={c.currency} /></td>
                      <td className="num">{formatPercent(s.sharePercent)}</td>
                      <td className="num"><Money amount={s.previousAmount} currency={c.currency} /></td>
                      <td className={`num ${changeClass(s.changePercent, kind)}`}>{formatPercent(s.changePercent)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        ))}
      </Card>
    </>
  );
}

/** Spending growth is bad news, income growth is good news. */
function changeClass(change: number | null, kind: CategoryKind): string {
  if (change === null || change === 0) {
    return "";
  }
  const up = change > 0;
  return up === (kind === "Income") ? "positive" : "negative";
}
