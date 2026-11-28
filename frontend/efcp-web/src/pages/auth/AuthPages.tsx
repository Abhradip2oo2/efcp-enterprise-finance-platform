import { zodResolver } from '@hookform/resolvers/zod';
import { ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { identityClient } from '../../api/identityClient';
import { useAuth } from '../../auth/AuthContext';
import type { AuthResponse } from '../../types/api';

const loginSchema = z.object({
  tenantSlug: z.string().min(2, 'Organization slug is required'),
  email: z.string().email('Valid email required'),
  password: z.string().min(1, 'Password is required')
});

type LoginForm = z.infer<typeof loginSchema>;

export function LoginPage() {
  const { setAuthSession } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<LoginForm>({ resolver: zodResolver(loginSchema) });

  const onSubmit = async (data: LoginForm) => {
    setError(null);
    try {
      const res = await identityClient.post<AuthResponse>('/auth/login', data);
      setAuthSession(res.data);
      navigate('/');
    } catch {
      setError('Invalid organization slug, email, or password.');
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-100 p-4">
      <div className="w-full max-w-md rounded-2xl bg-white p-8 shadow-sm border border-slate-200">
        <div className="flex items-center gap-2 text-indigo-600 mb-4">
          <ShieldCheck className="h-7 w-7" />
          <span className="font-bold text-lg text-slate-900">EFCP Sign In</span>
        </div>

        {error && <div className="mb-4 rounded-lg bg-rose-50 p-3 text-sm text-rose-700">{error}</div>}

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700">Organization Slug</label>
            <input
              {...register('tenantSlug')}
              placeholder="acme-fin"
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
            />
            {errors.tenantSlug && <p className="mt-1 text-xs text-rose-600">{errors.tenantSlug.message}</p>}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700">Email</label>
            <input
              {...register('email')}
              type="email"
              placeholder="admin@acme.com"
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
            />
            {errors.email && <p className="mt-1 text-xs text-rose-600">{errors.email.message}</p>}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700">Password</label>
            <input
              {...register('password')}
              type="password"
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
            />
            {errors.password && <p className="mt-1 text-xs text-rose-600">{errors.password.message}</p>}
          </div>

          <button
            type="submit"
            disabled={isSubmitting}
            className="w-full rounded-lg bg-indigo-600 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50"
          >
            {isSubmitting ? 'Signing in...' : 'Sign In'}
          </button>
        </form>

        <div className="mt-4 flex items-center justify-between text-xs text-slate-600">
          <Link to="/register" className="text-indigo-600 hover:underline">Register Organization</Link>
          <Link to="/forgot-password" className="hover:underline">Forgot password?</Link>
        </div>
      </div>
    </div>
  );
}

const registerSchema = z.object({
  organizationName: z.string().min(2, 'Organization name required'),
  slug: z.string().min(3).regex(/^[a-z0-9-]+$/, 'Lowercase letters, numbers, hyphens only'),
  gstStateCode: z.string().length(2, '2-character GST state code required'),
  adminFullName: z.string().min(2, 'Admin full name required'),
  adminEmail: z.string().email('Valid email required'),
  password: z
    .string()
    .min(8, 'Minimum 8 characters required')
    .regex(/[A-Z]/, 'Password must include an uppercase letter')
    .regex(/[a-z]/, 'Password must include a lowercase letter')
    .regex(/[0-9]/, 'Password must include a number')
    .regex(/[^a-zA-Z0-9]/, 'Password must include a special character (e.g. @, #, !)')
});

type RegisterForm = z.infer<typeof registerSchema>;

export function RegisterOrganizationPage() {
  const { setAuthSession } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<RegisterForm>({
    resolver: zodResolver(registerSchema),
    defaultValues: { gstStateCode: '27' }
  });

  const onSubmit = async (data: RegisterForm) => {
    setError(null);
    try {
      const res = await identityClient.post<AuthResponse>('/auth/register-organization', data);
      setAuthSession(res.data);
      navigate('/');
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { detail?: string; title?: string; errors?: Record<string, string[]> } } };
      const fieldErrors = axiosErr.response?.data?.errors
        ? Object.values(axiosErr.response.data.errors).flat().join(' ')
        : null;
      setError(fieldErrors || axiosErr.response?.data?.detail || axiosErr.response?.data?.title || 'Registration failed.');
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-100 p-4">
      <div className="w-full max-w-lg rounded-2xl bg-white p-8 shadow-sm border border-slate-200">
        <h1 className="text-xl font-bold text-slate-900 mb-4">Create Organization Workspace</h1>
        {error && <div className="mb-4 rounded-lg bg-rose-50 p-3 text-sm text-rose-700">{error}</div>}

        <form onSubmit={handleSubmit(onSubmit)} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div className="sm:col-span-2">
            <label className="block text-sm font-medium text-slate-700">Organization Name</label>
            <input {...register('organizationName')} className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.organizationName && <p className="text-xs text-rose-600">{errors.organizationName.message}</p>}
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Workspace Slug</label>
            <input {...register('slug')} placeholder="acme-fin" className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.slug && <p className="text-xs text-rose-600">{errors.slug.message}</p>}
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">GST State Code</label>
            <input {...register('gstStateCode')} maxLength={2} className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.gstStateCode && <p className="text-xs text-rose-600">{errors.gstStateCode.message}</p>}
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Admin Name</label>
            <input {...register('adminFullName')} className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.adminFullName && <p className="text-xs text-rose-600">{errors.adminFullName.message}</p>}
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-700">Admin Email</label>
            <input {...register('adminEmail')} type="email" className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.adminEmail && <p className="text-xs text-rose-600">{errors.adminEmail.message}</p>}
          </div>
          <div className="sm:col-span-2">
            <label className="block text-sm font-medium text-slate-700">Password</label>
            <input {...register('password')} type="password" className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            {errors.password && <p className="text-xs text-rose-600">{errors.password.message}</p>}
          </div>
          <button
            type="submit"
            disabled={isSubmitting}
            className="sm:col-span-2 rounded-lg bg-indigo-600 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700"
          >
            {isSubmitting ? 'Provisioning tenant...' : 'Register Organization'}
          </button>
        </form>

        <p className="mt-4 text-xs text-slate-600">
          Already registered? <Link to="/login" className="text-indigo-600 hover:underline">Sign in</Link>
        </p>
      </div>
    </div>
  );
}

export function ForgotPasswordPage() {
  const [sent, setSent] = useState(false);
  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-100 p-4">
      <div className="w-full max-w-md rounded-2xl bg-white p-8 shadow-sm border border-slate-200">
        <h1 className="text-xl font-bold mb-2">Forgot Password</h1>
        <p className="text-sm text-slate-600 mb-4">Enter your work email to request a reset link from your organization administrator.</p>
        {sent ? (
          <p className="text-sm text-emerald-700 bg-emerald-50 p-3 rounded-lg">If an account exists, reset instructions have been queued.</p>
        ) : (
          <form onSubmit={(e) => { e.preventDefault(); setSent(true); }} className="space-y-4">
            <input type="email" required placeholder="you@company.com" className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" />
            <button type="submit" className="w-full rounded-lg bg-indigo-600 py-2 text-sm font-semibold text-white">Send Reset Link</button>
          </form>
        )}
        <Link to="/login" className="mt-4 inline-block text-xs text-indigo-600 hover:underline">Back to login</Link>
      </div>
    </div>
  );
}

export function ResetPasswordPage() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-slate-100 p-4">
      <div className="w-full max-w-md rounded-2xl bg-white p-8 shadow-sm border border-slate-200">
        <h1 className="text-xl font-bold mb-2">Reset Password</h1>
        <p className="text-sm text-slate-600 mb-4">Set a new strong password for your EFCP account.</p>
        <Link to="/login" className="text-xs text-indigo-600 hover:underline">Return to login</Link>
      </div>
    </div>
  );
}
