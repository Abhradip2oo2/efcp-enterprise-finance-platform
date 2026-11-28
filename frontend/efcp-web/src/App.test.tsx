import { MutationCache, QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it } from 'vitest';
import { AppRoutes } from './App';
import { extractApiErrorMessage } from './api/errorUtils';
import { setStoredSession } from './api/httpSetup';
import { AuthProvider } from './auth/AuthContext';
import { ToastProvider, notifyToast } from './components/ToastContext';

function renderWithRouter(initialRoute: string) {
  const qc = new QueryClient({
    mutationCache: new MutationCache({
      onError: (err) => notifyToast.error(extractApiErrorMessage(err))
    }),
    defaultOptions: { queries: { retry: false } }
  });
  return render(
    <QueryClientProvider client={qc}>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={[initialRoute]}>
            <AppRoutes />
          </MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </QueryClientProvider>
  );
}

describe('EFCP Frontend', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('redirects unauthenticated users to login and validates empty login form', async () => {
    renderWithRouter('/');
    expect(await screen.findByText(/EFCP Sign In/i)).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));
    await waitFor(() => {
      expect(screen.getByText(/Organization slug is required/i)).toBeInTheDocument();
    });
  });

  it('renders role-specific navigation based on user permissions', async () => {
    setStoredSession({
      accessToken: 'test-token',
      refreshToken: 'test-refresh',
      user: {
        userId: '11111111-1111-1111-1111-111111111111',
        tenantId: '22222222-2222-2222-2222-222222222222',
        tenantSlug: 'acme-fin',
        email: 'emp@acme.com',
        fullName: 'Employee User',
        departmentId: null,
        roles: ['Employee'],
        permissions: ['invoices.read', 'invoices.create', 'vendors.read']
      }
    });

    renderWithRouter('/');

    expect(await screen.findByText(/Employee User/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Invoices/i })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Vendors/i })).toBeInTheDocument();

    // Admin/Approver links must NOT be shown to Employee
    expect(screen.queryByText(/Audit Logs/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/Approval Inbox/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/User Management/i)).not.toBeInTheDocument();
  });

  it('blocks unauthorized direct route access with Access Denied message', async () => {
    setStoredSession({
      accessToken: 'test-token',
      refreshToken: 'test-refresh',
      user: {
        userId: '11111111-1111-1111-1111-111111111111',
        tenantId: '22222222-2222-2222-2222-222222222222',
        tenantSlug: 'acme-fin',
        email: 'emp@acme.com',
        fullName: 'Employee User',
        departmentId: null,
        roles: ['Employee'],
        permissions: ['invoices.read']
      }
    });

    renderWithRouter('/compliance/audit-logs');
    expect(await screen.findByText(/Access Denied/i)).toBeInTheDocument();
    expect(screen.getByText(/audit\.read/i)).toBeInTheDocument();
  });

  it('extracts backend ProblemDetails messages and displays toast alerts', async () => {
    render(
      <ToastProvider>
        <div>App</div>
      </ToastProvider>
    );

    const msg = extractApiErrorMessage({
      response: {
        status: 422,
        data: { detail: 'Vendor must be active and verified before submitting an invoice.' }
      }
    });
    expect(msg).toBe('Vendor must be active and verified before submitting an invoice.');

    notifyToast.error(msg);
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Vendor must be active and verified before submitting an invoice.'
    );
  });
});
