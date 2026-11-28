import { MutationCache, QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { extractApiErrorMessage } from './api/errorUtils';
import { AuthProvider } from './auth/AuthContext';
import { AppLayout } from './components/AppLayout';
import { ProtectedRoute } from './components/ProtectedRoute';
import { ToastProvider, notifyToast } from './components/ToastContext';
import { ForgotPasswordPage, LoginPage, RegisterOrganizationPage, ResetPasswordPage } from './pages/auth/AuthPages';
import { AuditLogsPage, NotificationsPage, SubscriptionsPage } from './pages/compliance/CompliancePages';
import { ApprovalHistoryPage, ApprovalInboxPage } from './pages/finance/ApprovalPages';
import { FinanceDashboardPage } from './pages/finance/FinanceDashboardPage';
import { CreateInvoicePage, InvoiceDetailPage, InvoicesPage } from './pages/finance/InvoicesPages';
import { PaymentsPage, ReportsPage } from './pages/finance/PaymentsAndReportsPages';
import { VendorDetailPage, VendorsPage } from './pages/finance/VendorsPages';
import { DepartmentsPage, OrganizationDashboardPage, RolesPage, TenantSettingsPage, UsersPage } from './pages/org/OrganizationPages';

const queryClient = new QueryClient({
  mutationCache: new MutationCache({
    onError: (error) => {
      notifyToast.error(extractApiErrorMessage(error));
    }
  }),
  defaultOptions: {
    queries: {
      staleTime: 15_000,
      retry: 1
    }
  }
});

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterOrganizationPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />

      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/" element={<FinanceDashboardPage />} />
          <Route path="/org" element={<OrganizationDashboardPage />} />
          <Route path="/org/departments" element={<DepartmentsPage />} />
          <Route path="/compliance/notifications" element={<NotificationsPage />} />

          <Route element={<ProtectedRoute requiredPermission="tenant.settings.manage" />}>
            <Route path="/org/settings" element={<TenantSettingsPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="users.manage" />}>
            <Route path="/org/users" element={<UsersPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="roles.manage" />}>
            <Route path="/org/roles" element={<RolesPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="audit.read" />}>
            <Route path="/compliance/audit-logs" element={<AuditLogsPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="subscriptions.manage" />}>
            <Route path="/compliance/subscriptions" element={<SubscriptionsPage />} />
          </Route>

          <Route element={<ProtectedRoute requiredPermission="vendors.read" />}>
            <Route path="/vendors" element={<VendorsPage />} />
            <Route path="/vendors/:id" element={<VendorDetailPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="invoices.read" />}>
            <Route path="/invoices" element={<InvoicesPage />} />
            <Route path="/invoices/:id" element={<InvoiceDetailPage />} />
            <Route path="/approvals/history" element={<ApprovalHistoryPage />} />
            <Route path="/payments" element={<PaymentsPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="invoices.create" />}>
            <Route path="/invoices/new" element={<CreateInvoicePage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="invoices.approve" />}>
            <Route path="/approvals/inbox" element={<ApprovalInboxPage />} />
          </Route>
          <Route element={<ProtectedRoute requiredPermission="reports.read" />}>
            <Route path="/reports" element={<ReportsPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <ToastProvider>
        <AuthProvider>
          <BrowserRouter>
            <AppRoutes />
          </BrowserRouter>
        </AuthProvider>
      </ToastProvider>
    </QueryClientProvider>
  );
}

export default App;
