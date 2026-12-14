import { lazy, Suspense } from "react";
import { Navigate, Outlet, Route, Routes, useLocation } from "react-router";
import { callbackPath } from "./auth/authClient";
import { ErrorBoundary } from "./components/ErrorBoundary";
import { HouseholdLayout } from "./components/Layout";
import { OfflineBanner } from "./components/OfflineBanner";
import { AuthCallbackPage } from "./pages/AuthCallbackPage";
import { HomeRedirect, HouseholdsPage } from "./pages/HouseholdsPage";
import { LoginPage, type LoginLocationState } from "./pages/LoginPage";
import { useSession, useSignOut } from "./session/SessionContext";
import { Card, ErrorBox, Loading } from "./components/ui";

const AuditPage = lazy(() => import("./pages/AuditPage").then((m) => ({ default: m.AuditPage })));
const BudgetsPage = lazy(() => import("./pages/BudgetsPage").then((m) => ({ default: m.BudgetsPage })));
const CategoriesPage = lazy(() => import("./pages/CategoriesPage").then((m) => ({ default: m.CategoriesPage })));
const DashboardPage = lazy(() => import("./pages/DashboardPage").then((m) => ({ default: m.DashboardPage })));
const MembersPage = lazy(() => import("./pages/MembersPage").then((m) => ({ default: m.MembersPage })));
const RecurringPage = lazy(() => import("./pages/RecurringPage").then((m) => ({ default: m.RecurringPage })));
const ReportsPage = lazy(() => import("./pages/ReportsPage").then((m) => ({ default: m.ReportsPage })));
const TransactionsPage = lazy(() => import("./pages/TransactionsPage").then((m) => ({ default: m.TransactionsPage })));

function RequireAccount() {
  const { status, error } = useSession();
  const signOut = useSignOut();
  const location = useLocation();
  if (status === "loading") {
    return <Loading />;
  }
  if (status === "anonymous") {
    const state: LoginLocationState = { from: location.pathname + location.search };
    return <Navigate to="/login" replace state={state} />;
  }
  if (status === "error") {
    // Провайдер підтвердив особу, але API не прийняв користувача (напр. e-mail уже зайнятий іншим обліковим записом).
    return (
      <div className="login-page">
        <Card title="Не вдалося відкрити профіль">
          <ErrorBox error={error} />
          <button className="btn" onClick={signOut}>Вийти</button>
        </Card>
      </div>
    );
  }
  return <Outlet />;
}

export function App() {
  const { status } = useSession();
  // Зовнішня межа ловить помилки сторінок поза каркасом домогосподарства (вхід, список домогосподарств).
  return (
    <ErrorBoundary>
    <OfflineBanner />
    <Suspense fallback={<Loading />}>
    <Routes>
      <Route path={callbackPath} element={<AuthCallbackPage />} />
      <Route path="/login" element={status === "authenticated" ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route element={<RequireAccount />}>
        <Route index element={<HomeRedirect />} />
        <Route path="households" element={<HouseholdsPage />} />
        <Route path="h/:householdId" element={<HouseholdLayout />}>
          <Route index element={<DashboardPage />} />
          <Route path="transactions" element={<TransactionsPage />} />
          <Route path="budgets" element={<BudgetsPage />} />
          <Route path="recurring" element={<RecurringPage />} />
          <Route path="reports" element={<ReportsPage />} />
          <Route path="categories" element={<CategoriesPage />} />
          <Route path="members" element={<MembersPage />} />
          <Route path="audit" element={<AuditPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
    </Suspense>
    </ErrorBoundary>
  );
}
