import { Bar, CartesianGrid, Cell, ComposedChart, Legend, Line, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import type { CategoryShare, TrendPoint } from "../api/types";
import { formatMoney, formatMonth, formatNumber } from "../lib/format";

export const palette = ["#2f6f5e", "#d08c32", "#4a74b8", "#b85450", "#7a5ea8", "#3c9aa0", "#9c8a2e", "#c2607f", "#5d7f3a", "#6b6f78"];

const compact = (value: number) => new Intl.NumberFormat("uk-UA", { notation: "compact", maximumFractionDigits: 1 }).format(value);

/** Доходи й витрати за місяцями стовпчиками, а баланс кожного місяця — лінією. */
export function TrendChart({ points, currency, height = 280 }: { points: TrendPoint[]; currency: string; height?: number }) {
  const data = points.map((p) => ({ ...p, label: formatMonth(p.month) }));
  return (
    <ResponsiveContainer width="100%" height={height}>
      <ComposedChart data={data} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
        <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="var(--line)" />
        <XAxis dataKey="label" tick={{ fontSize: 12 }} tickLine={false} axisLine={false} />
        <YAxis tickFormatter={compact} tick={{ fontSize: 12 }} tickLine={false} axisLine={false} width={48} />
        <Tooltip formatter={(value, name) => [formatMoney(Number(value), currency), String(name)]} />
        <Legend wrapperStyle={{ fontSize: 13 }} />
        <Bar dataKey="incomes" name="Доходи" fill="var(--income)" radius={[3, 3, 0, 0]} maxBarSize={28} />
        <Bar dataKey="expenses" name="Витрати" fill="var(--expense)" radius={[3, 3, 0, 0]} maxBarSize={28} />
        <Line dataKey="balance" name="Баланс" stroke="var(--accent)" strokeWidth={2} dot={{ r: 3 }} type="monotone" />
      </ComposedChart>
    </ResponsiveContainer>
  );
}

/** Кільцева діаграма часток категорій із загальною сумою в центрі. */
export function ShareChart({ shares, total, currency }: { shares: CategoryShare[]; total: number; currency: string }) {
  const top = shares.slice(0, 8);
  const rest = shares.slice(8).reduce((sum, s) => sum + s.amount, 0);
  const data = [...top.map((s) => ({ name: s.categoryName, value: s.amount })), ...(rest > 0 ? [{ name: "Інші", value: rest }] : [])];
  return (
    <div className="share-chart">
      <ResponsiveContainer width="100%" height={260}>
        <PieChart>
          <Pie data={data} dataKey="value" nameKey="name" innerRadius={70} outerRadius={110} paddingAngle={1} stroke="none">
            {data.map((d, i) => <Cell key={d.name} fill={palette[i % palette.length]} />)}
          </Pie>
          <Tooltip formatter={(value, name) => [`${formatMoney(Number(value), currency)} (${formatNumber((Number(value) / total) * 100, 1)} %)`, String(name)]} />
        </PieChart>
      </ResponsiveContainer>
      <div className="share-total">
        <small className="muted">Усього</small>
        <strong>{formatMoney(total, currency)}</strong>
      </div>
    </div>
  );
}
