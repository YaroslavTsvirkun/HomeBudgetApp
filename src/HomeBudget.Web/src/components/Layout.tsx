import { Suspense, useEffect, useRef, useState } from "react";
import { NavLink, Outlet, useLocation, useNavigate, useParams } from "react-router";
import { useHouseholds } from "../api/queries";
import { useSession, useSignOut } from "../session/SessionContext";
import { roleLabels } from "../lib/format";
import { ErrorBoundary } from "./ErrorBoundary";
import { ThemeSwitch } from "./ThemeSwitch";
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

const sidebarId = "app-sidebar";

/** Розділ за адресою /h/:id/<розділ>; для огляду — порожній рядок. */
function sectionOf(pathname: string): string {
  return pathname.split("/")[3] ?? "";
}

/**
 * Каркас сторінок одного домогосподарства: навігація, перемикач домогосподарств і поточний користувач.
 * На вузькому екрані бічна панель стає висувним меню з кнопкою у верхній панелі.
 */
export function HouseholdLayout() {
  const { householdId } = useParams();
  const navigate = useNavigate();
  const location = useLocation();
  const { account } = useSession();
  const signOut = useSignOut();
  const households = useHouseholds();
  // Меню відкрите лише на тій адресі, де його відкрили: перехід у розділ закриває його без окремого ефекту.
  const [menuOpenedAt, setMenuOpenedAt] = useState<string | null>(null);
  const menuOpen = menuOpenedAt === location.pathname;
  const menuButton = useRef<HTMLButtonElement>(null);
  const sidebar = useRef<HTMLElement>(null);

  useEffect(() => {
    if (!menuOpen) {
      return undefined;
    }
    sidebar.current?.querySelector<HTMLElement>("a.nav-link")?.focus();
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        setMenuOpenedAt(null);
        menuButton.current?.focus();
      }
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [menuOpen]);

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
        <button className="btn" onClick={() => void navigate("/households")}>До списку домогосподарств</button>
      </div>
    );
  }

  const section = sections.find((s) => s.to === sectionOf(location.pathname)) ?? sections[0];

  return (
    <div className="app-shell">
      <header className="topbar">
        <button
          ref={menuButton}
          type="button"
          className="menu-button"
          aria-expanded={menuOpen}
          aria-controls={sidebarId}
          aria-label="Меню"
          onClick={() => setMenuOpenedAt(menuOpen ? null : location.pathname)}
        >
          ☰
        </button>
        <div className="topbar-title">
          <strong>{section?.label}</strong>
          <small>{current.name}</small>
        </div>
      </header>

      {menuOpen ? <button type="button" className="sidebar-backdrop open" tabIndex={-1} aria-label="Закрити меню" onClick={() => setMenuOpenedAt(null)} /> : null}

      <aside id={sidebarId} ref={sidebar} className={menuOpen ? "sidebar open" : "sidebar"} aria-label="Навігація">
        <div className="brand">
          <img src="/favicon.svg" alt="" width={28} height={28} />
          <span>Домашній бюджет</span>
        </div>

        <label className="sidebar-label" htmlFor="household-switch">Домогосподарство</label>
        <select
          id="household-switch"
          className="household-switch"
          value={current.id}
          onChange={(e) => void (e.target.value === "__new" ? navigate("/households") : navigate(`/h/${e.target.value}`))}
        >
          {households.data.map((x) => (
            <option key={x.id} value={x.id}>{x.name}</option>
          ))}
          <option value="__new">+ Інше / нове…</option>
        </select>
        <div className="sidebar-role">Ваша роль: <strong>{roleLabels[current.myRole]}</strong> · {current.baseCurrency}</div>

        <nav className="nav">
          {sections.map((s) => (
            // Перехід на іншу адресу закриває меню сам, а клацання по поточному розділу — через onClick.
            <NavLink key={s.to} to={s.to} end={s.end} onClick={() => setMenuOpenedAt(null)} className={({ isActive }) => (isActive ? "nav-link active" : "nav-link")}>
              <span className="nav-icon" aria-hidden="true">{s.icon}</span>
              {s.label}
            </NavLink>
          ))}
        </nav>

        <ThemeSwitch />
        <div className="sidebar-user">
          <div>
            <strong>{account?.displayName}</strong>
            <small className="muted">{account?.email}</small>
          </div>
          <ActionButton onClick={signOut}>Вийти</ActionButton>
        </div>
      </aside>

      <main className="content">
        {/* Ключ — адреса сторінки: після переходу в інший розділ межа помилок скидається. */}
        <ErrorBoundary key={location.pathname}>
          <Suspense fallback={<Loading />}>
            <Outlet />
          </Suspense>
        </ErrorBoundary>
      </main>
    </div>
  );
}
