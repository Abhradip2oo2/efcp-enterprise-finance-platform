const STATUS_STYLES: Record<string, string> = {
  Draft: 'bg-slate-100 text-slate-700',
  Submitted: 'bg-blue-100 text-blue-800',
  PendingApproval: 'bg-amber-100 text-amber-800',
  Pending: 'bg-amber-100 text-amber-800',
  Active: 'bg-emerald-100 text-emerald-800',
  Approved: 'bg-emerald-100 text-emerald-800',
  Verified: 'bg-emerald-100 text-emerald-800',
  Paid: 'bg-green-100 text-green-800',
  PaymentPending: 'bg-indigo-100 text-indigo-800',
  ChangesRequested: 'bg-orange-100 text-orange-800',
  Rejected: 'bg-rose-100 text-rose-800',
  Cancelled: 'bg-slate-200 text-slate-600',
  Trialing: 'bg-purple-100 text-purple-800'
};

export function StatusBadge({ status }: { status: string }) {
  const cls = STATUS_STYLES[status] ?? 'bg-slate-100 text-slate-700';
  return (
    <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${cls}`}>
      {status}
    </span>
  );
}
