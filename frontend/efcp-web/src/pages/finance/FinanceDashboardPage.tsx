import { useQuery } from '@tanstack/react-query';
import { CheckCircle2, Clock, FileText, IndianRupee } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { financeClient } from '../../api/financeClient';
import { useAuth } from '../../auth/AuthContext';
import type { FinancialSummaryReport } from '../../types/api';

const PIE_COLORS = ['#6366f1', '#f59e0b', '#10b981', '#ef4444'];

export function FinanceDashboardPage() {
  const { hasPermission } = useAuth();
  const canReadReports = hasPermission('reports.read');

  const { data } = useQuery({
    queryKey: ['reports', 'summary'],
    queryFn: async () => (await financeClient.get<FinancialSummaryReport>('/reports/summary')).data,
    enabled: canReadReports
  });

  if (!canReadReports) {
    return (
      <div className="rounded-xl bg-white p-6 border border-slate-200">
        <h1 className="text-xl font-bold">Welcome to EFCP</h1>
        <p className="mt-2 text-sm text-slate-600">
          Use the navigation menu to create invoices, track vendors, or review notifications assigned to your role.
        </p>
      </div>
    );
  }

  const statusBreakdown = data
    ? [
        { name: 'Draft', value: data.draftInvoices },
        { name: 'Pending', value: data.pendingInvoices },
        { name: 'Approved/Paid', value: data.approvedInvoices + data.paidInvoices },
        { name: 'Rejected', value: data.rejectedInvoices }
      ].filter((x) => x.value > 0)
    : [];

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-slate-900">Finance Operations Dashboard</h1>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-indigo-600 text-sm font-medium"><FileText className="h-4 w-4" /> Total Invoices</div>
          <p className="mt-2 text-2xl font-bold">{data?.totalInvoices ?? 0}</p>
        </div>
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-amber-600 text-sm font-medium"><Clock className="h-4 w-4" /> Pending Approval</div>
          <p className="mt-2 text-2xl font-bold">{data?.pendingInvoices ?? 0}</p>
        </div>
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-emerald-600 text-sm font-medium"><CheckCircle2 className="h-4 w-4" /> Approved Spend</div>
          <p className="mt-2 text-2xl font-bold">₹{(data?.totalApprovedSpend ?? 0).toLocaleString()}</p>
        </div>
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <div className="flex items-center gap-2 text-green-600 text-sm font-medium"><IndianRupee className="h-4 w-4" /> Paid Spend</div>
          <p className="mt-2 text-2xl font-bold">₹{(data?.totalPaidSpend ?? 0).toLocaleString()}</p>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <h2 className="font-semibold mb-4">Monthly Spending (INR)</h2>
          <div className="h-64">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={data?.monthlySpending ?? []}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="month" />
                <YAxis />
                <Tooltip />
                <Bar dataKey="totalAmount" fill="#4f46e5" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="rounded-xl bg-white p-5 border border-slate-200">
          <h2 className="font-semibold mb-4">Invoice Lifecycle Breakdown</h2>
          <div className="h-64">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie data={statusBreakdown} dataKey="value" nameKey="name" outerRadius={80} label>
                  {statusBreakdown.map((_, idx) => (
                    <Cell key={idx} fill={PIE_COLORS[idx % PIE_COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </div>
        </div>
      </div>
    </div>
  );
}
