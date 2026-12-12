import { Suspense } from "react";
import { NavLink, Outlet, useNavigate, useParams } from "react-router";
import { useHouseholds } from "../api/queries";
import { useSession, useSignOut } from "../session/SessionContext";
import { roleLabels } from "../lib/format";
import { ActionButton, ErrorBox, Loading } from "./ui";

const sections = [
  { to: "", label: "Огляд", icon: "◧", end: true },
  { to: "transactions", label: "Транзакції", icon: "⇄" },
  { to: "budgets", label: "Бюджети", icon: "◔" },
  { to: "recurring", label: "Регулярні платежі", icon: "↻" },
  { to: "reports", label: "Звіти", icon: "▤" },
  { to: "categories", label: "Категорії", icon: "◈" },
  { to: "members", label: "Учасники", icon: "☺" },
  { to: "audit", label: "Журнал аудиту", icon: "✓" },
];

/** Каркас сторінок одного домогосподарства: навігація, перемикач домогосподарств і поточний користувач. */
export function HouseholdLayout() {
  const { householdId } = useParams();
  const navigate = useNavigate();
  const { account } = useSession();
  const signOut = useSignOut();
  const households = useHouseholds();

  if (households.isPending) {
    return <Loading />;
  }
  if (households.error) {
    return <div className="center-page"><ErrorBox error={households.error} /></div>;
  }

  const current = households.data.find((x) => x.id === householdId);
  if (!current) {
    return (
      <div className="center-page">
        <div className="alert alert-error">Домогосподарство не знайдено або у вас немає до нього доступу.</div>
        <button className="btn" onClick={() => navigate("/households")}>До списку домогосподарств</button>
      </div>
    );
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <img src="/favicon.svg" alt="" width={28} height={28} />
          <span>Домашній бюджет</span>
        </div>

        <label className="sidebar-label" htmlFor="household-switch">Домогосподарство</label>
        <select
          id="household-switch"
          className="household-switch"
          value={current.id}
          onChange={(e) => (e.target.value === "__new" ? navigate("/households") : navigate(`/h/${e.target.value}`))}
        >
          {households.data.map((x) => (
            <option key={x.id} value={x.id}>{x.name}</option>
          ))}
          <option value="__new">+ Інше / нове…</option>
        </select>
        <div className="sidebar-role">Ваша роль: <strong>{roleLabels[current.myRole]}</strong> · {current.baseCurrency}</div>

        <nav className="nav">
          {sections.map((s) => (
            <NavLink key={s.to} to={s.to} end={s.end} className={({ isActive }) => (isActive ? "nav-link active" : "nav-link")}>
              <span className="nav-icon" aria-hidden="true">{s.icon}</span>
              {s.label}
            </NavLink>
          ))}
        </nav>

        <div className="sidebar-user">
          <div>
            <strong>{account?.displayName}</strong>
            <small className="muted">{account?.email}</small>
          </div>
          <ActionButton onClick={signOut}>Вийти</ActionButton>
        </div>
      </aside>

      <main className="content">
        <Suspense fallback={<Loading />}>
          <Outlet />
        </Suspense>
      </main>
    </div>
  );
}
