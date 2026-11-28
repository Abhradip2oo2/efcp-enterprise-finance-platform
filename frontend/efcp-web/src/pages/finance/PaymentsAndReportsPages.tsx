import { useQuery } from '@tanstack/react-query';
import { Download } from 'lucide-react';
import { financeClient } from '../../api/financeClient';
import { extractApiErrorMessage } from '../../api/errorUtils';
import { useAuth } from '../../auth/AuthContext';
import { StatusBadge } from '../../components/StatusBadge';
import { useToast } from '../../components/ToastContext';
import type { FinancialSummaryReport, GstSummaryRow, PagedResult, PaymentItem } from '../../types/api';

export function PaymentsPage() {
  const { data } = useQuery({
    queryKey: ['payments'],
    queryFn: async () => (await financeClient.get<PagedResult<PaymentItem>>('/payments')).data
  });

  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold">Payment Tracking</h1>
      <div className="rounded-xl bg-white border border-slate-200 overflow-x-auto">
        <table className="w-full text-sm text-left">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
            <tr>
              <th className="px-4 py-3">Invoice #</th>
              <th className="px-4 py-3">Amount</th>
              <th className="px-4 py-3">Method</th>
              <th className="px-4 py-3">Reference</th>
              <th className="px-4 py-3">Status</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.items.map((p) => (
              <tr key={p.id}>
                <td className="px-4 py-3 font-medium">{p.invoiceNumber}</td>
                <td className="px-4 py-3 font-semibold">₹{p.amount.toLocaleString()}</td>
                <td className="px-4 py-3">{p.paymentMethod}</td>
                <td className="px-4 py-3 font-mono text-xs">{p.paymentReference}</td>
                <td className="px-4 py-3"><StatusBadge status={p.status} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function ReportsPage() {
  const { hasPermission } = useAuth();
  const toast = useToast();
  const { data: summary } = useQuery({
    queryKey: ['reports', 'summary'],
    queryFn: async () => (await financeClient.get<FinancialSummaryReport>('/reports/summary')).data
  });
  const { data: gst } = useQuery({
    queryKey: ['reports', 'gst'],
    queryFn: async () => (await financeClient.get<GstSummaryRow[]>('/reports/gst')).data
  });

  const downloadExport = async (format: 'xlsx' | 'pdf') => {
    try {
      const res = await financeClient.get<Blob>(`/reports/export?format=${format}`, { responseType: 'blob' });
      const url = URL.createObjectURL(res.data);
      const a = document.createElement('a');
      a.href = url;
      a.download = `efcp-report.${format}`;
      a.click();
      URL.revokeObjectURL(url);
      toast.success(`Exported ${format.toUpperCase()} report.`);
    } catch (err) {
      toast.error(extractApiErrorMessage(err, `Failed to export ${format.toUpperCase()} report.`));
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold">Financial &amp; GST Reports</h1>
        {hasPermission('reports.export') && (
          <div className="flex gap-2">
            <button type="button" onClick={() => downloadExport('xlsx')} className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3 py-1.5 text-sm font-semibold text-white">
              <Download className="h-4 w-4" /> Excel (.xlsx)
            </button>
            <button type="button" onClick={() => downloadExport('pdf')} className="inline-flex items-center gap-1.5 rounded-lg bg-indigo-600 px-3 py-1.5 text-sm font-semibold text-white">
              <Download className="h-4 w-4" /> PDF
            </button>
          </div>
        )}
      </div>

      <div className="rounded-xl bg-white p-5 border border-slate-200">
        <h2 className="font-semibold mb-3">GST Tax Summary</h2>
        <table className="w-full text-sm text-left">
          <thead className="border-b border-slate-200 text-slate-600">
            <tr><th className="py-2">Tax Type</th><th>Rate</th><th>Taxable Amount</th><th>Tax Amount</th></tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {gst?.map((g, i) => (
              <tr key={i}>
                <td className="py-2 font-medium">{g.taxType}</td>
                <td>{g.ratePercent}%</td>
                <td>₹{g.taxableAmount.toLocaleString()}</td>
                <td className="font-semibold">₹{g.taxAmount.toLocaleString()}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="rounded-xl bg-white p-5 border border-slate-200">
        <h2 className="font-semibold mb-2">Turnaround &amp; Top Vendors</h2>
        <p className="text-sm text-slate-600 mb-3">Average Approval Turnaround: <strong>{summary?.averageApprovalTurnaroundHours ?? 0} hrs</strong></p>
        <div className="space-y-1 text-sm">
          {summary?.vendorSpending.map((v) => (
            <div key={v.vendorId} className="flex justify-between py-1 border-b border-slate-100">
              <span>{v.vendorName} ({v.invoiceCount} invoices)</span>
              <span className="font-semibold">₹{v.totalAmount.toLocaleString()}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
