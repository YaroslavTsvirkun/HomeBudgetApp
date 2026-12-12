import { useCategoryReport, useSummary, useTrend } from "../api/queries";
import { CategoryKind } from "../api/types";
import { ShareChart, TrendChart, palette } from "../components/charts";
import { KindSwitch, PeriodFilter } from "../components/domain";
import { Card, DataTable, Money, Note, PageHeader, QueryState, Segmented } from "../components/ui";
import { formatDate, formatMonth, formatPercent } from "../lib/format";
import { addMonths, monthOf, monthPeriod, resolvePeriod, today } from "../lib/period";
import { periodChoiceParams, readEnum, readPeriodChoice, useFilterParams } from "../lib/searchParams";
import { useHousehold } from "../session/household";

const TrendRange = { Half: "6", Year: "12", TwoYears: "24", ThreeYears: "36" } as const;
type TrendRange = (typeof TrendRange)[keyof typeof TrendRange];
const trendRanges = Object.values(TrendRange);

export function ReportsPage() {
  const { household } = useHousehold();
  const { params, update } = useFilterParams();
  const range = readEnum(params, "months", TrendRange) ?? TrendRange.Year;
  const periodChoice = readPeriodChoice(params);
  const period = resolvePeriod(periodChoice);
  const kind = readEnum(params, "kind", CategoryKind) ?? CategoryKind.Expense;

  const currentMonth = monthOf(today());
  const trendPeriod = { from: monthPeriod(addMonths(currentMonth, -(Number(range) - 1))).from, to: monthPeriod(currentMonth).to };

  const trend = useTrend(household.id, trendPeriod);
  const summary = useSummary(household.id, period);
  const breakdown = useCategoryReport(household.id, period, kind);

  return (
    <>
      <PageHeader title="Звіти" subtitle="Динаміка доходів і витрат, підсумки та структура за категоріями" />

      <Card
        title="Помісячна динаміка"
        actions={<Segmented value={range} options={trendRanges.map((r) => ({ value: r, label: `${r} міс.` }))} onChange={(r: TrendRange) => update({ months: r === TrendRange.Year ? undefined : r })} />}
      >
        <QueryState query={trend} isEmpty={(d) => d.currencies.length === 0} empty="За цей період операцій немає." />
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
          <PeriodFilter value={periodChoice} onChange={(choice) => update(periodChoiceParams(choice))} />
        </div>
      </Card>

      <Card title={`Підсумки за ${formatDate(period.from)} — ${formatDate(period.to)}`}>
        <QueryState query={summary} isEmpty={(d) => d.balances.length === 0} empty="За період операцій немає." />
        {summary.data && summary.data.balances.length > 0 ? (
          <DataTable head={<><th>Валюта</th><th className="num">Доходи</th><th className="num">Витрати</th><th className="num">Баланс</th><th className="num">Норма заощаджень</th></>}>
            {summary.data.balances.map((b) => (
              <tr key={b.currency}>
                <td>{b.currency}</td>
                <td className="num positive"><Money amount={b.incomes} currency={b.currency} /></td>
                <td className="num negative"><Money amount={b.expenses} currency={b.currency} /></td>
                <td className="num"><Money amount={b.balance} currency={b.currency} signed /></td>
                <td className="num">{formatPercent(b.savingsRatePercent)}</td>
              </tr>
            ))}
          </DataTable>
        ) : null}
      </Card>

      <Card title="Структура за категоріями" actions={<KindSwitch value={kind} onChange={(k) => update({ kind: k === CategoryKind.Expense ? undefined : k })} plural />}>
        <QueryState
          query={breakdown}
          isEmpty={(d) => d.currencies.length === 0}
          empty={`За період немає ${kind === CategoryKind.Expense ? "витрат" : "доходів"}.`}
        />
        {breakdown.data?.currencies.map((c) => (
          <div key={c.currency} className="breakdown">
            <ShareChart shares={c.categories} total={c.total} currency={c.currency} />
            <div>
              <Note>
                Порівняння з {formatDate(breakdown.data.previousFrom)} — {formatDate(breakdown.data.previousTo)}: було <Money amount={c.previousTotal} currency={c.currency} />,
                зміна <strong>{formatPercent(c.changePercent)}</strong>; у середньому <Money amount={c.averagePerDay} currency={c.currency} /> на день.
              </Note>
              <DataTable head={<><th>Категорія</th><th className="num">Сума</th><th className="num">Частка</th><th className="num">Попередній період</th><th className="num">Зміна</th></>}>
                {c.categories.map((s, i) => (
                  <tr key={s.categoryId}>
                    <td><span className="swatch" style={{ background: palette[Math.min(i, 8) % palette.length] }} />{s.parentName ? <span className="muted">{s.parentName} / </span> : null}{s.categoryName}</td>
                    <td className="num"><Money amount={s.amount} currency={c.currency} /></td>
                    <td className="num">{formatPercent(s.sharePercent)}</td>
                    <td className="num"><Money amount={s.previousAmount} currency={c.currency} /></td>
                    <td className={`num ${changeClass(s.changePercent, kind)}`}>{formatPercent(s.changePercent)}</td>
                  </tr>
                ))}
              </DataTable>
            </div>
          </div>
        ))}
      </Card>
    </>
  );
}

/** Зростання витрат — погана новина, зростання доходів — добра. */
function changeClass(change: number | null, kind: CategoryKind): string {
  if (change === null || change === 0) {
    return "";
  }
  const up = change > 0;
  return up === (kind === CategoryKind.Income) ? "positive" : "negative";
}
