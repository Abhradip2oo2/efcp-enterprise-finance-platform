import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { financeClient } from '../../api/financeClient';
import { StatusBadge } from '../../components/StatusBadge';
import { useToast } from '../../components/ToastContext';
import type { ApprovalHistoryItem, ApprovalStepDto, PagedResult } from '../../types/api';

export function ApprovalInboxPage() {
  const toast = useToast();
  const qc = useQueryClient();
  const [comment, setComment] = useState('');

  const { data } = useQuery({
    queryKey: ['approvals', 'inbox'],
    queryFn: async () => (await financeClient.get<PagedResult<ApprovalStepDto>>('/approvals/inbox')).data
  });

  const act = useMutation({
    mutationFn: async ({ stepId, action }: { stepId: string; action: 'approve' | 'reject' | 'request-changes' }) =>
      financeClient.post(`/approvals/steps/${stepId}/${action}`, { comment: comment || (action === 'approve' ? 'Approved' : 'Needs review') }),
    onSuccess: (_, vars) => {
      setComment('');
      qc.invalidateQueries({ queryKey: ['approvals'] });
      const msg =
        vars.action === 'approve'
          ? 'Approval step approved.'
          : vars.action === 'reject'
            ? 'Invoice rejected.'
            : 'Changes requested from submitter.';
      toast.success(msg);
    }
  });

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">Approval Inbox</h1>
        <input
          value={comment}
          onChange={(e) => setComment(e.target.value)}
          placeholder="Optional approval / rejection comment"
          className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm w-72"
        />
      </div>

      <div className="space-y-3">
        {data?.items.map((step) => (
          <div key={step.stepId} className="rounded-xl bg-white p-5 border border-slate-200 flex flex-wrap items-center justify-between gap-4">
            <div>
              <Link to={`/invoices/${step.invoiceId}`} className="font-bold text-indigo-600 hover:underline">
                {step.invoiceNumber}
              </Link>
              <span className="ml-2 text-sm text-slate-600">· {step.vendorName}</span>
              <p className="text-sm font-semibold mt-1">{step.currency} {step.grandTotal.toLocaleString()}</p>
              <p className="text-xs text-slate-500">Step {step.stepOrder} · Role: {step.requiredRoleName}</p>
            </div>
            <div className="flex gap-2">
              <button type="button" onClick={() => act.mutate({ stepId: step.stepId, action: 'approve' })} className="rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white">
                Approve
              </button>
              <button type="button" onClick={() => act.mutate({ stepId: step.stepId, action: 'request-changes' })} className="rounded-lg bg-amber-600 px-3 py-1.5 text-xs font-semibold text-white">
                Request Changes
              </button>
              <button type="button" onClick={() => act.mutate({ stepId: step.stepId, action: 'reject' })} className="rounded-lg bg-rose-600 px-3 py-1.5 text-xs font-semibold text-white">
                Reject
              </button>
            </div>
          </div>
        ))}
        {data?.items.length === 0 && <p className="text-sm text-slate-500">No pending approval steps in your queue.</p>}
      </div>
    </div>
  );
}

export function ApprovalHistoryPage() {
  const { data } = useQuery({
    queryKey: ['approvals', 'history'],
    queryFn: async () => (await financeClient.get<PagedResult<ApprovalHistoryItem>>('/approvals/history')).data
  });

  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold">Approval History</h1>
      <div className="rounded-xl bg-white border border-slate-200 overflow-x-auto">
        <table className="w-full text-sm text-left">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
            <tr>
              <th className="px-4 py-3">Invoice #</th>
              <th className="px-4 py-3">Step</th>
              <th className="px-4 py-3">Decision</th>
              <th className="px-4 py-3">Comment</th>
              <th className="px-4 py-3">Acted At</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.items.map((h) => (
              <tr key={h.actionId}>
                <td className="px-4 py-3 font-medium">{h.invoiceNumber}</td>
                <td className="px-4 py-3">{h.stepOrder}</td>
                <td className="px-4 py-3"><StatusBadge status={h.decision === 'Approve' ? 'Approved' : h.decision} /></td>
                <td className="px-4 py-3 text-slate-600">{h.comment ?? '—'}</td>
                <td className="px-4 py-3 text-xs text-slate-500">{new Date(h.actedAtUtc).toLocaleString()}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
