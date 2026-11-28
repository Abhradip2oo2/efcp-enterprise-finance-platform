import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { financeClient } from '../../api/financeClient';
import { extractApiErrorMessage } from '../../api/errorUtils';
import { useAuth } from '../../auth/AuthContext';
import { StatusBadge } from '../../components/StatusBadge';
import { useToast } from '../../components/ToastContext';
import type { ApprovalStepDto, DocumentItem, InvoiceDetail, InvoiceSummary, PagedResult, Vendor } from '../../types/api';

export function InvoicesPage() {
  const { hasPermission } = useAuth();
  const [status, setStatus] = useState('');

  const { data } = useQuery({
    queryKey: ['invoices', status],
    queryFn: async () => (await financeClient.get<PagedResult<InvoiceSummary>>(`/invoices?status=${encodeURIComponent(status)}`)).data
  });

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold">Invoices</h1>
        <div className="flex gap-2">
          <select value={status} onChange={(e) => setStatus(e.target.value)} className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm">
            <option value="">All Statuses</option>
            <option value="Draft">Draft</option>
            <option value="PendingApproval">Pending Approval</option>
            <option value="Approved">Approved</option>
            <option value="PaymentPending">Payment Pending</option>
            <option value="Paid">Paid</option>
            <option value="Rejected">Rejected</option>
          </select>
          {hasPermission('invoices.create') && (
            <Link to="/invoices/new" className="rounded-lg bg-indigo-600 px-4 py-1.5 text-sm font-semibold text-white">
              + New Invoice
            </Link>
          )}
        </div>
      </div>

      <div className="rounded-xl bg-white border border-slate-200 overflow-x-auto">
        <table className="w-full text-sm text-left">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
            <tr>
              <th className="px-4 py-3">Invoice #</th>
              <th className="px-4 py-3">Vendor</th>
              <th className="px-4 py-3">Date</th>
              <th className="px-4 py-3">Grand Total</th>
              <th className="px-4 py-3">Status</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.items.map((inv) => (
              <tr key={inv.id} className="hover:bg-slate-50">
                <td className="px-4 py-3 font-medium">
                  <Link to={`/invoices/${inv.id}`} className="text-indigo-600 hover:underline">{inv.invoiceNumber}</Link>
                </td>
                <td className="px-4 py-3">{inv.vendorName}</td>
                <td className="px-4 py-3 text-slate-600">{inv.invoiceDate}</td>
                <td className="px-4 py-3 font-semibold">{inv.currency} {inv.grandTotal.toLocaleString()}</td>
                <td className="px-4 py-3"><StatusBadge status={inv.status} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function CreateInvoicePage() {
  const navigate = useNavigate();
  const toast = useToast();
  const [vendorId, setVendorId] = useState('');
  const [invoiceNumber, setInvoiceNumber] = useState('');
  const [invoiceDate, setInvoiceDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [dueDate, setDueDate] = useState(() => new Date(Date.now() + 30 * 86400000).toISOString().slice(0, 10));
  const [description, setDescription] = useState('Consulting Services');
  const [quantity, setQuantity] = useState(1);
  const [unitPrice, setUnitPrice] = useState(10000);
  const [gstRatePercent, setGstRatePercent] = useState(18);
  const [error, setError] = useState<string | null>(null);

  const { data: vendors } = useQuery({
    queryKey: ['vendors', 'verified'],
    queryFn: async () => (await financeClient.get<PagedResult<Vendor>>('/vendors?isActive=true&pageSize=100')).data
  });

  const previewTaxable = quantity * unitPrice;
  const previewTax = Math.round(previewTaxable * (gstRatePercent / 100) * 100) / 100;
  const previewTotal = previewTaxable + previewTax;

  const createMutation = useMutation({
    mutationFn: async () => {
      const res = await financeClient.post<InvoiceDetail>(
        '/invoices',
        {
          vendorId,
          departmentId: null,
          invoiceNumber,
          invoiceDate,
          dueDate,
          notes: null,
          items: [{ description, hsnSacCode: '998311', quantity, unitPrice, discountAmount: 0, gstRatePercent }]
        },
        { headers: { 'Idempotency-Key': crypto.randomUUID() } }
      );
      return res.data;
    },
    onSuccess: (created) => {
      toast.success(`Draft invoice ${created.invoiceNumber} created.`);
      navigate(`/invoices/${created.id}`);
    },
    onError: (err) => setError(extractApiErrorMessage(err, 'Could not create invoice.'))
  });

  return (
    <div className="max-w-2xl space-y-4">
      <h1 className="text-2xl font-bold">Create Draft Invoice</h1>
      {error && <div className="rounded-lg bg-rose-50 p-3 text-sm text-rose-700">{error}</div>}

      <form
        onSubmit={(e) => { e.preventDefault(); setError(null); createMutation.mutate(); }}
        className="rounded-xl bg-white p-6 border border-slate-200 space-y-4"
      >
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700">Vendor</label>
            <select value={vendorId} onChange={(e) => setVendorId(e.target.value)} required className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm">
              <option value="">Select vendor...</option>
              {vendors?.items.map((v) => (
                <option key={v.id} value={v.id}>{v.legalName} ({v.verificationStatus})</option>
              ))}
            </select>
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Invoice Number</label>
            <input value={invoiceNumber} onChange={(e) => setInvoiceNumber(e.target.value)} required placeholder="INV-2026-001" className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Invoice Date</label>
            <input type="date" value={invoiceDate} onChange={(e) => setInvoiceDate(e.target.value)} required className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Due Date</label>
            <input type="date" value={dueDate} onChange={(e) => setDueDate(e.target.value)} required className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          </div>
        </div>

        <div className="border-t border-slate-200 pt-4 grid grid-cols-1 sm:grid-cols-4 gap-3">
          <input value={description} onChange={(e) => setDescription(e.target.value)} required placeholder="Line description" className="sm:col-span-2 rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          <input type="number" min={1} value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} className="rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          <input type="number" min={0} value={unitPrice} onChange={(e) => setUnitPrice(Number(e.target.value))} className="rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          <select value={gstRatePercent} onChange={(e) => setGstRatePercent(Number(e.target.value))} className="rounded-lg border border-slate-300 px-3 py-2 text-sm">
            <option value={0}>0% GST</option>
            <option value={5}>5% GST</option>
            <option value={12}>12% GST</option>
            <option value={18}>18% GST</option>
            <option value={28}>28% GST</option>
          </select>
          <div className="sm:col-span-3 flex items-center justify-end text-sm text-slate-600">
            Estimated Total: <span className="ml-2 font-bold text-slate-900">₹{previewTotal.toLocaleString()}</span> (Tax ₹{previewTax.toLocaleString()})
          </div>
        </div>

        <button type="submit" disabled={createMutation.isPending} className="rounded-lg bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white">
          {createMutation.isPending ? 'Calculating GST & Saving...' : 'Create Draft Invoice'}
        </button>
      </form>
    </div>
  );
}

export function InvoiceDetailPage() {
  const { id } = useParams();
  const { hasPermission } = useAuth();
  const toast = useToast();
  const qc = useQueryClient();

  const { data: invoice } = useQuery({
    queryKey: ['invoice', id],
    queryFn: async () => (await financeClient.get<InvoiceDetail>(`/invoices/${id}`)).data
  });

  const { data: docs } = useQuery({
    queryKey: ['documents', id],
    queryFn: async () => (await financeClient.get<DocumentItem[]>(`/documents?invoiceId=${id}`)).data
  });

  const submitInvoice = useMutation({
    mutationFn: async () => (await financeClient.post<ApprovalStepDto[]>(`/invoices/${id}/submit`)).data,
    onSuccess: (steps) => {
      qc.invalidateQueries({ queryKey: ['invoice', id] });
      toast.success(
        steps.length > 0
          ? `Invoice submitted for approval (${steps.length} approval step${steps.length > 1 ? 's' : ''}).`
          : 'Invoice submitted and automatically approved.'
      );
    }
  });

  const recordPayment = useMutation({
    mutationFn: () =>
      financeClient.post(`/invoices/${id}/payments`, {
        amount: invoice!.grandTotal,
        paymentMethod: 'NEFT',
        paymentReference: `UTR-${Date.now()}`
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['invoice', id] });
      toast.success('Payment recorded — invoice marked as Paid.');
    }
  });

  if (!invoice) return <p className="text-sm text-slate-500">Loading invoice...</p>;

  return (
    <div className="space-y-6">
      <div className="rounded-xl bg-white p-6 border border-slate-200 flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{invoice.invoiceNumber}</h1>
          <p className="text-sm text-slate-600">{invoice.vendorName} (State {invoice.vendorStateCode}) · Due {invoice.dueDate}</p>
        </div>
        <div className="flex items-center gap-3">
          <StatusBadge status={invoice.status} />
          {invoice.status === 'Draft' && hasPermission('invoices.submit') && (
            <button type="button" onClick={() => submitInvoice.mutate()} className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white">
              Submit for Approval
            </button>
          )}
          {(invoice.status === 'Approved' || invoice.status === 'PaymentPending') && hasPermission('payments.record') && (
            <button type="button" onClick={() => recordPayment.mutate()} className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white">
              Mark Paid (Full)
            </button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 rounded-xl bg-white p-5 border border-slate-200">
          <h2 className="font-semibold mb-3">Line Items</h2>
          <table className="w-full text-sm text-left">
            <thead className="border-b border-slate-200 text-slate-500">
              <tr><th className="py-2">Description</th><th>Qty</th><th>Rate</th><th>Taxable</th><th>GST</th></tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {invoice.items.map((item) => (
                <tr key={item.id}>
                  <td className="py-2">{item.description}</td>
                  <td>{item.quantity}</td>
                  <td>{item.unitPrice.toLocaleString()}</td>
                  <td>{item.taxableAmount.toLocaleString()}</td>
                  <td>{item.taxAmount.toLocaleString()} ({item.gstRatePercent}%)</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="rounded-xl bg-white p-5 border border-slate-200 space-y-3">
          <h2 className="font-semibold">GST &amp; Totals</h2>
          {invoice.taxes.map((t, i) => (
            <div key={i} className="flex justify-between text-sm text-slate-600">
              <span>{t.taxType} ({t.ratePercent}%)</span>
              <span>{invoice.currency} {t.taxAmount.toLocaleString()}</span>
            </div>
          ))}
          <div className="border-t border-slate-200 pt-2 flex justify-between font-bold text-base">
            <span>Grand Total</span>
            <span>{invoice.currency} {invoice.grandTotal.toLocaleString()}</span>
          </div>
          <div className="pt-3 border-t border-slate-200">
            <p className="text-xs font-semibold uppercase text-slate-500 mb-1">Attachments ({docs?.length ?? 0})</p>
            {docs?.map((d) => (
              <p key={d.id} className="text-xs text-indigo-600">{d.fileName}</p>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
