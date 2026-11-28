import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { identityClient } from '../../api/identityClient';
import { StatusBadge } from '../../components/StatusBadge';
import { useToast } from '../../components/ToastContext';
import type { AuditLogItem, NotificationItem, PagedResult, SubscriptionPlan, TenantSubscription } from '../../types/api';

export function AuditLogsPage() {
  const [entityType, setEntityType] = useState('');
  const { data } = useQuery({
    queryKey: ['audit-logs', entityType],
    queryFn: async () =>
      (await identityClient.get<PagedResult<AuditLogItem>>(`/audit-logs?entityType=${encodeURIComponent(entityType)}&pageSize=30`)).data
  });

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">Immutable Audit Trail</h1>
        <input
          value={entityType}
          onChange={(e) => setEntityType(e.target.value)}
          placeholder="Filter EntityType (User, Invoice...)"
          className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm"
        />
      </div>
      <div className="rounded-xl bg-white border border-slate-200 overflow-x-auto">
        <table className="w-full text-sm text-left">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
            <tr>
              <th className="px-4 py-3">Timestamp (UTC)</th>
              <th className="px-4 py-3">Service</th>
              <th className="px-4 py-3">Action</th>
              <th className="px-4 py-3">Entity</th>
              <th className="px-4 py-3">Details</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.items.map((a) => (
              <tr key={a.id}>
                <td className="px-4 py-3 text-xs font-mono text-slate-500">{new Date(a.occurredAtUtc).toLocaleString()}</td>
                <td className="px-4 py-3">{a.sourceService}</td>
                <td className="px-4 py-3 font-medium">{a.action}</td>
                <td className="px-4 py-3 text-xs">{a.entityType} ({a.entityId.slice(0, 8)})</td>
                <td className="px-4 py-3 text-xs font-mono text-slate-600 max-w-xs truncate">{a.afterJson ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function NotificationsPage() {
  const qc = useQueryClient();
  const { data } = useQuery({
    queryKey: ['notifications', 'list'],
    queryFn: async () => (await identityClient.get<PagedResult<NotificationItem>>('/notifications?pageSize=30')).data
  });

  const markRead = useMutation({
    mutationFn: (id: string) => identityClient.patch(`/notifications/${id}/read`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['notifications'] })
  });

  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold">Notification Center</h1>
      <div className="space-y-2">
        {data?.items.map((n) => (
          <div key={n.id} className={`rounded-xl border p-4 flex items-start justify-between ${n.isRead ? 'bg-white border-slate-200' : 'bg-indigo-50 border-indigo-200'}`}>
            <div>
              <p className="font-semibold text-sm">{n.title}</p>
              <p className="text-sm text-slate-600 mt-0.5">{n.message}</p>
              <p className="text-xs text-slate-400 mt-1">{new Date(n.createdAtUtc).toLocaleString()}</p>
            </div>
            {!n.isRead && (
              <button
                type="button"
                onClick={() => markRead.mutate(n.id)}
                className="text-xs font-semibold text-indigo-600 hover:underline"
              >
                Mark read
              </button>
            )}
          </div>
        ))}
        {data?.items.length === 0 && <p className="text-sm text-slate-500">No notifications yet.</p>}
      </div>
    </div>
  );
}

export function SubscriptionsPage() {
  const toast = useToast();
  const qc = useQueryClient();
  const { data: current } = useQuery({
    queryKey: ['subscription', 'current'],
    queryFn: async () => (await identityClient.get<TenantSubscription>('/subscriptions/current')).data
  });
  const { data: plans } = useQuery({
    queryKey: ['subscription', 'plans'],
    queryFn: async () => (await identityClient.get<SubscriptionPlan[]>('/subscriptions/plans')).data
  });

  const upgrade = useMutation({
    mutationFn: (planCode: string) => identityClient.put('/subscriptions/current', { planCode }),
    onSuccess: (_, planCode) => {
      qc.invalidateQueries({ queryKey: ['subscription', 'current'] });
      toast.success(`Subscription plan switched to ${planCode}.`);
    }
  });

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">Subscription &amp; Plan Limits</h1>
      {current && (
        <div className="rounded-xl bg-white p-5 border border-slate-200 flex items-center justify-between">
          <div>
            <p className="text-sm text-slate-500">Current Plan</p>
            <p className="text-xl font-bold">{current.planName} ({current.planCode})</p>
            <p className="text-xs text-slate-500 mt-1">
              Limits: {current.maxUsers} users · {current.maxMonthlyInvoices} invoices/mo · {current.maxStorageMb} MB storage
            </p>
          </div>
          <StatusBadge status={current.status} />
        </div>
      )}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        {plans?.map((p) => (
          <div key={p.id} className="rounded-xl bg-white p-5 border border-slate-200 flex flex-col justify-between">
            <div>
              <h3 className="font-bold text-lg">{p.name}</h3>
              <p className="text-2xl font-bold mt-2">₹{p.monthlyPrice.toLocaleString()}<span className="text-xs font-normal text-slate-500">/mo</span></p>
              <ul className="mt-3 text-xs text-slate-600 space-y-1">
                <li>Up to {p.maxUsers} users</li>
                <li>Up to {p.maxMonthlyInvoices} monthly invoices</li>
                <li>{p.maxStorageMb} MB document storage</li>
              </ul>
            </div>
            <button
              type="button"
              disabled={current?.planCode === p.code || upgrade.isPending}
              onClick={() => upgrade.mutate(p.code)}
              className="mt-4 w-full rounded-lg bg-indigo-600 py-2 text-sm font-semibold text-white disabled:bg-slate-200 disabled:text-slate-500"
            >
              {current?.planCode === p.code ? 'Current Plan' : `Switch to ${p.code}`}
            </button>
          </div>
        ))}
      </div>
    </div>
  );
}
