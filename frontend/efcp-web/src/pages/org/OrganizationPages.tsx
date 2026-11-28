import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Building2, Shield, Users } from 'lucide-react';
import { useState } from 'react';
import { identityClient } from '../../api/identityClient';
import { StatusBadge } from '../../components/StatusBadge';
import { useToast } from '../../components/ToastContext';
import type { Department, PagedResult, RoleItem, TenantSettings, TenantSubscription, UserItem } from '../../types/api';

export function OrganizationDashboardPage() {
  const { data: tenant } = useQuery({
    queryKey: ['tenant', 'current'],
    queryFn: async () => (await identityClient.get<TenantSettings>('/tenants/current')).data
  });
  const { data: sub } = useQuery({
    queryKey: ['subscription', 'current'],
    queryFn: async () => (await identityClient.get<TenantSubscription>('/subscriptions/current')).data
  });
  const { data: depts } = useQuery({
    queryKey: ['departments'],
    queryFn: async () => (await identityClient.get<Department[]>('/departments')).data
  });

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-slate-900">Organization Overview</h1>
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-indigo-600 text-sm font-medium"><Building2 className="h-4 w-4" /> Workspace</div>
          <p className="mt-2 text-lg font-bold">{tenant?.name ?? '—'}</p>
          <p className="text-xs text-slate-500">Slug: {tenant?.slug} · GST State: {tenant?.gstStateCode}</p>
        </div>
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-emerald-600 text-sm font-medium"><Shield className="h-4 w-4" /> Subscription</div>
          <p className="mt-2 text-lg font-bold">{sub?.planName ?? '—'}</p>
          <div className="mt-1"><StatusBadge status={sub?.status ?? 'Active'} /></div>
        </div>
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-amber-600 text-sm font-medium"><Users className="h-4 w-4" /> Departments</div>
          <p className="mt-2 text-2xl font-bold">{depts?.length ?? 0}</p>
          <p className="text-xs text-slate-500">Active organizational units</p>
        </div>
      </div>
    </div>
  );
}

export function TenantSettingsPage() {
  const toast = useToast();
  const qc = useQueryClient();
  const { data } = useQuery({
    queryKey: ['tenant', 'current'],
    queryFn: async () => (await identityClient.get<TenantSettings>('/tenants/current')).data
  });

  const [name, setName] = useState('');
  const [gstStateCode, setGstStateCode] = useState('');

  const mutation = useMutation({
    mutationFn: async () => {
      await identityClient.put('/tenants/current/settings', {
        name: name || data?.name,
        gstStateCode: gstStateCode || data?.gstStateCode,
        currency: data?.currency ?? 'INR',
        fiscalYearStartMonth: data?.fiscalYearStartMonth ?? 4
      });
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['tenant', 'current'] });
      toast.success('Tenant settings saved.');
    }
  });

  return (
    <div className="max-w-xl space-y-4">
      <h1 className="text-2xl font-bold">Tenant Settings</h1>
      <div className="rounded-xl bg-white p-6 border border-slate-200 space-y-4">
        <div>
          <label className="block text-sm font-medium text-slate-700">Organization Name</label>
          <input
            defaultValue={data?.name}
            onChange={(e) => setName(e.target.value)}
            className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">GST State Code</label>
          <input
            defaultValue={data?.gstStateCode}
            maxLength={2}
            onChange={(e) => setGstStateCode(e.target.value)}
            className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
          />
        </div>
        <button
          type="button"
          onClick={() => mutation.mutate()}
          className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700"
        >
          {mutation.isPending ? 'Saving...' : 'Save Settings'}
        </button>
      </div>
    </div>
  );
}

export function UsersPage() {
  const toast = useToast();
  const qc = useQueryClient();
  const [email, setEmail] = useState('');
  const [fullName, setFullName] = useState('');
  const [password, setPassword] = useState('StrongPass@2026');
  const [role, setRole] = useState('Employee');
  const [inviteMessage, setInviteMessage] = useState<string | null>(null);
  const [inviteError, setInviteError] = useState<string | null>(null);

  const { data } = useQuery({
    queryKey: ['users'],
    queryFn: async () => (await identityClient.get<PagedResult<UserItem>>('/users?pageSize=50')).data
  });

  const createUser = useMutation({
    mutationFn: async () => {
      const res = await identityClient.post<UserItem>('/users', { email, fullName, password, departmentId: null, roles: [role] });
      return res.data;
    },
    onSuccess: (created) => {
      setInviteError(null);
      const msg = created.invitationEmailSent
        ? `User ${created.email} created and invitation email dispatched.`
        : `User ${created.email} created (email delivery skipped or unavailable).`;
      setInviteMessage(msg);
      toast.success(msg);
      setEmail('');
      setFullName('');
      qc.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (err: unknown) => {
      setInviteMessage(null);
      const axiosErr = err as { response?: { data?: { detail?: string; errors?: Record<string, string[]> } } };
      const fieldErr = axiosErr.response?.data?.errors
        ? Object.values(axiosErr.response.data.errors).flat().join(' ')
        : null;
      setInviteError(fieldErr || axiosErr.response?.data?.detail || 'Could not invite user.');
    }
  });

  const toggleStatus = useMutation({
    mutationFn: async ({ id, isActive }: { id: string; isActive: boolean }) =>
      identityClient.patch(`/users/${id}/status`, { isActive }),
    onSuccess: (_, vars) => {
      qc.invalidateQueries({ queryKey: ['users'] });
      toast.success(vars.isActive ? 'User activated.' : 'User deactivated.');
    }
  });

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">User Management</h1>

      {inviteMessage && (
        <div className="rounded-lg bg-emerald-50 border border-emerald-200 p-3 text-sm text-emerald-800">{inviteMessage}</div>
      )}
      {inviteError && (
        <div className="rounded-lg bg-rose-50 border border-rose-200 p-3 text-sm text-rose-700">{inviteError}</div>
      )}

      <form
        onSubmit={(e) => { e.preventDefault(); createUser.mutate(); }}
        className="rounded-xl bg-white p-4 border border-slate-200 grid grid-cols-1 md:grid-cols-5 gap-3"
      >
        <input value={fullName} onChange={(e) => setFullName(e.target.value)} required placeholder="Full Name" className="rounded-lg border border-slate-300 px-3 py-2 text-sm" />
        <input value={email} onChange={(e) => setEmail(e.target.value)} required type="email" placeholder="Email" className="rounded-lg border border-slate-300 px-3 py-2 text-sm" />
        <input value={password} onChange={(e) => setPassword(e.target.value)} required type="password" placeholder="Password" className="rounded-lg border border-slate-300 px-3 py-2 text-sm" />
        <select value={role} onChange={(e) => setRole(e.target.value)} className="rounded-lg border border-slate-300 px-3 py-2 text-sm">
          <option value="Employee">Employee</option>
          <option value="DepartmentManager">DepartmentManager</option>
          <option value="FinanceManager">FinanceManager</option>
          <option value="OrganizationAdmin">OrganizationAdmin</option>
          <option value="Auditor">Auditor</option>
          <option value="Vendor">Vendor</option>
        </select>
        <button type="submit" className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white">Invite User</button>
      </form>

      <div className="rounded-xl bg-white border border-slate-200 overflow-hidden">
        <table className="w-full text-sm text-left">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
            <tr>
              <th className="px-4 py-3">Name</th>
              <th className="px-4 py-3">Email</th>
              <th className="px-4 py-3">Roles</th>
              <th className="px-4 py-3">Status</th>
              <th className="px-4 py-3 text-right">Action</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.items.map((u) => (
              <tr key={u.id}>
                <td className="px-4 py-3 font-medium">{u.fullName}</td>
                <td className="px-4 py-3 text-slate-600">{u.email}</td>
                <td className="px-4 py-3">{u.roles.join(', ')}</td>
                <td className="px-4 py-3"><StatusBadge status={u.isActive ? 'Active' : 'Cancelled'} /></td>
                <td className="px-4 py-3 text-right">
                  <button
                    type="button"
                    onClick={() => toggleStatus.mutate({ id: u.id, isActive: !u.isActive })}
                    className="text-xs font-medium text-indigo-600 hover:underline"
                  >
                    {u.isActive ? 'Deactivate' : 'Activate'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function RolesPage() {
  const { data } = useQuery({
    queryKey: ['roles'],
    queryFn: async () => (await identityClient.get<RoleItem[]>('/roles')).data
  });

  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold">Roles &amp; Permissions</h1>
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        {data?.map((r) => (
          <div key={r.id} className="rounded-xl bg-white p-5 border border-slate-200">
            <h3 className="font-semibold text-slate-900">{r.name}</h3>
            <p className="text-xs text-slate-500 mb-3">{r.description}</p>
            <div className="flex flex-wrap gap-1.5">
              {r.permissions.map((p) => (
                <span key={p} className="rounded bg-slate-100 px-2 py-0.5 text-[11px] font-mono text-slate-700">{p}</span>
              ))}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

export function DepartmentsPage() {
  const toast = useToast();
  const qc = useQueryClient();
  const [name, setName] = useState('');
  const [code, setCode] = useState('');

  const { data } = useQuery({
    queryKey: ['departments'],
    queryFn: async () => (await identityClient.get<Department[]>('/departments')).data
  });

  const createDept = useMutation({
    mutationFn: () => identityClient.post('/departments', { name, code, managerUserId: null }),
    onSuccess: () => {
      setName('');
      setCode('');
      qc.invalidateQueries({ queryKey: ['departments'] });
      toast.success('Department created.');
    }
  });

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">Departments</h1>
      <form onSubmit={(e) => { e.preventDefault(); createDept.mutate(); }} className="rounded-xl bg-white p-4 border border-slate-200 flex flex-wrap gap-3">
        <input value={name} onChange={(e) => setName(e.target.value)} required placeholder="Department Name" className="rounded-lg border border-slate-300 px-3 py-2 text-sm flex-1" />
        <input value={code} onChange={(e) => setCode(e.target.value)} required placeholder="Code (e.g. FIN)" className="rounded-lg border border-slate-300 px-3 py-2 text-sm w-40" />
        <button type="submit" className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white">Add Department</button>
      </form>
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        {data?.map((d) => (
          <div key={d.id} className="rounded-xl bg-white p-4 border border-slate-200">
            <p className="font-semibold">{d.name}</p>
            <p className="text-xs font-mono text-slate-500 mt-1">{d.code}</p>
          </div>
        ))}
      </div>
    </div>
  );
}
