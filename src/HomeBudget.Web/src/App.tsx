import { lazy, Suspense } from "react";
import { Navigate, Outlet, Route, Routes } from "react-router";
import { HouseholdLayout } from "./components/Layout";
import { HomeRedirect, HouseholdsPage } from "./pages/HouseholdsPage";
import { LoginPage } from "./pages/LoginPage";
import { useSession } from "./session/SessionContext";
import { Loading } from "./components/ui";

const AuditPage = lazy(() => import("./pages/AuditPage").then((m) => ({ default: m.AuditPage })));
const BudgetsPage = lazy(() => import("./pages/BudgetsPage").then((m) => ({ default: m.BudgetsPage })));
const CategoriesPage = lazy(() => import("./pages/CategoriesPage").then((m) => ({ default: m.CategoriesPage })));
const DashboardPage = lazy(() => import("./pages/DashboardPage").then((m) => ({ default: m.DashboardPage })));
const MembersPage = lazy(() => import("./pages/MembersPage").then((m) => ({ default: m.MembersPage })));
const RecurringPage = lazy(() => import("./pages/RecurringPage").then((m) => ({ default: m.RecurringPage })));
const ReportsPage = lazy(() => import("./pages/ReportsPage").then((m) => ({ default: m.ReportsPage })));
const TransactionsPage = lazy(() => import("./pages/TransactionsPage").then((m) => ({ default: m.TransactionsPage })));

function RequireAccount() {
  const { account } = useSession();
  return account ? <Outlet /> : <Navigate to="/login" replace />;
}

export function App() {
  const { account } = useSession();
  return (
    <Suspense fallback={<Loading />}>
    <Routes>
      <Route path="/login" element={account ? <Navigate to="/" replace /> : <LoginPage />} />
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
  );
}
