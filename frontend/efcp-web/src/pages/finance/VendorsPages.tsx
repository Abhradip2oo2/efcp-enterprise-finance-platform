import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useParams } from 'react-router-dom';
import { z } from 'zod';
import { financeClient } from '../../api/financeClient';
import { useAuth } from '../../auth/AuthContext';
import { StatusBadge } from '../../components/StatusBadge';
import { useToast } from '../../components/ToastContext';
import type { PagedResult, Vendor } from '../../types/api';

const vendorSchema = z.object({
  legalName: z.string().min(2),
  gstin: z.string().length(15, 'GSTIN must be 15 characters'),
  pan: z.string().length(10, 'PAN must be 10 characters'),
  stateCode: z.string().length(2),
  contactEmail: z.string().email(),
  contactPhone: z.string().optional()
});

type VendorForm = z.infer<typeof vendorSchema>;

export function VendorsPage() {
  const { hasPermission } = useAuth();
  const toast = useToast();
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [showCreate, setShowCreate] = useState(false);

  const { data } = useQuery({
    queryKey: ['vendors', search],
    queryFn: async () => (await financeClient.get<PagedResult<Vendor>>(`/vendors?search=${encodeURIComponent(search)}`)).data
  });

  const { register, handleSubmit, reset, formState: { errors } } = useForm<VendorForm>({
    resolver: zodResolver(vendorSchema),
    defaultValues: { stateCode: '27' }
  });

  const createVendor = useMutation({
    mutationFn: (payload: VendorForm) => financeClient.post('/vendors', payload),
    onSuccess: () => {
      reset();
      setShowCreate(false);
      qc.invalidateQueries({ queryKey: ['vendors'] });
      toast.success('Vendor registered successfully.');
    }
  });

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold">Vendors</h1>
        <div className="flex gap-2">
          <input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search name / GSTIN..."
            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm"
          />
          {hasPermission('vendors.create') && (
            <button
              type="button"
              onClick={() => setShowCreate((s) => !s)}
              className="rounded-lg bg-indigo-600 px-4 py-1.5 text-sm font-semibold text-white"
            >
              {showCreate ? 'Cancel' : '+ Register Vendor'}
            </button>
          )}
        </div>
      </div>

      {showCreate && (
        <form onSubmit={handleSubmit((v) => createVendor.mutate(v))} className="rounded-xl bg-white p-5 border border-slate-200 grid grid-cols-1 md:grid-cols-3 gap-3">
          <div>
            <input {...register('legalName')} placeholder="Legal Name" className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.legalName && <p className="text-xs text-rose-600">{errors.legalName.message}</p>}
          </div>
          <div>
            <input {...register('gstin')} placeholder="15-char GSTIN" className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.gstin && <p className="text-xs text-rose-600">{errors.gstin.message}</p>}
          </div>
          <div>
            <input {...register('pan')} placeholder="10-char PAN" className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.pan && <p className="text-xs text-rose-600">{errors.pan.message}</p>}
          </div>
          <div>
            <input {...register('stateCode')} maxLength={2} placeholder="State Code (27)" className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          </div>
          <div>
            <input {...register('contactEmail')} type="email" placeholder="Contact Email" className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
          </div>
          <button type="submit" className="rounded-lg bg-indigo-600 py-2 text-sm font-semibold text-white">Save Vendor</button>
        </form>
      )}

      <div className="rounded-xl bg-white border border-slate-200 overflow-x-auto">
        <table className="w-full text-sm text-left">
          <thead className="bg-slate-50 border-b border-slate-200 text-slate-600">
            <tr>
              <th className="px-4 py-3">Legal Name</th>
              <th className="px-4 py-3">GSTIN</th>
              <th className="px-4 py-3">State</th>
              <th className="px-4 py-3">Verification</th>
              <th className="px-4 py-3">Active</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {data?.items.map((v) => (
              <tr key={v.id} className="hover:bg-slate-50">
                <td className="px-4 py-3 font-medium">
                  <Link to={`/vendors/${v.id}`} className="text-indigo-600 hover:underline">{v.legalName}</Link>
                </td>
                <td className="px-4 py-3 font-mono text-xs">{v.gstin}</td>
                <td className="px-4 py-3">{v.stateCode}</td>
                <td className="px-4 py-3"><StatusBadge status={v.verificationStatus} /></td>
                <td className="px-4 py-3"><StatusBadge status={v.isActive ? 'Active' : 'Cancelled'} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function VendorDetailPage() {
  const { id } = useParams();
  const { hasPermission } = useAuth();
  const toast = useToast();
  const qc = useQueryClient();

  const { data: vendor } = useQuery({
    queryKey: ['vendor', id],
    queryFn: async () => (await financeClient.get<Vendor>(`/vendors/${id}`)).data
  });

  const verify = useMutation({
    mutationFn: (approved: boolean) => financeClient.patch(`/vendors/${id}/verify`, { approved, remarks: approved ? 'Verified by Finance' : 'Rejected' }),
    onSuccess: (_, approved) => {
      qc.invalidateQueries({ queryKey: ['vendor', id] });
      toast.success(approved ? 'Vendor verified and ready for invoicing.' : 'Vendor verification rejected.');
    }
  });

  if (!vendor) return <p className="text-sm text-slate-500">Loading vendor...</p>;

  return (
    <div className="max-w-2xl space-y-4">
      <div className="rounded-xl bg-white p-6 border border-slate-200">
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold">{vendor.legalName}</h1>
            <p className="text-sm font-mono text-slate-600 mt-1">GSTIN: {vendor.gstin} · PAN: {vendor.pan}</p>
          </div>
          <StatusBadge status={vendor.verificationStatus} />
        </div>
        <div className="mt-4 text-sm text-slate-600 space-y-1">
          <p>State Code: {vendor.stateCode}</p>
          <p>Contact: {vendor.contactEmail} {vendor.contactPhone ? `· ${vendor.contactPhone}` : ''}</p>
        </div>

        {hasPermission('vendors.verify') && vendor.verificationStatus !== 'Verified' && (
          <div className="mt-5 flex gap-2">
            <button type="button" onClick={() => verify.mutate(true)} className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white">
              Verify Vendor
            </button>
            <button type="button" onClick={() => verify.mutate(false)} className="rounded-lg bg-rose-600 px-4 py-2 text-sm font-semibold text-white">
              Reject Vendor
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
