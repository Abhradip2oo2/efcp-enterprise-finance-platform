import { useQuery } from '@tanstack/react-query';
import {
  BarChart3,
  Bell,
  Building2,
  CheckSquare,
  ChevronLeft,
  ChevronRight,
  CreditCard,
  FileSpreadsheet,
  FileText,
  History,
  LayoutDashboard,
  LogOut,
  Menu,
  ShieldAlert,
  ShieldCheck,
  Store,
  Users,
  Wallet
} from 'lucide-react';
import { useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { identityClient } from '../api/identityClient';
import { useAuth } from '../auth/AuthContext';
import type { NotificationItem, PagedResult } from '../types/api';

interface NavItem {
  to: string;
  label: string;
  icon: typeof LayoutDashboard;
  permission?: string;
}

const NAV_SECTIONS: { title: string; items: NavItem[] }[] = [
  {
    title: 'Overview',
    items: [
      { to: '/', label: 'Finance Dashboard', icon: LayoutDashboard },
      { to: '/org', label: 'Org Dashboard', icon: Building2 }
    ]
  },
  {
    title: 'Finance Operations',
    items: [
      { to: '/vendors', label: 'Vendors', icon: Store, permission: 'vendors.read' },
      { to: '/invoices', label: 'Invoices', icon: FileText, permission: 'invoices.read' },
      { to: '/approvals/inbox', label: 'Approval Inbox', icon: CheckSquare, permission: 'invoices.approve' },
      { to: '/approvals/history', label: 'Approval History', icon: History, permission: 'invoices.read' },
      { to: '/payments', label: 'Payments', icon: Wallet, permission: 'invoices.read' },
      { to: '/reports', label: 'Financial Reports', icon: BarChart3, permission: 'reports.read' }
    ]
  },
  {
    title: 'Organization & Compliance',
    items: [
      { to: '/org/users', label: 'Users', icon: Users, permission: 'users.manage' },
      { to: '/org/roles', label: 'Roles & Permissions', icon: ShieldCheck, permission: 'roles.manage' },
      { to: '/org/departments', label: 'Departments', icon: FileSpreadsheet },
      { to: '/org/settings', label: 'Tenant Settings', icon: Building2, permission: 'tenant.settings.manage' },
      { to: '/compliance/audit-logs', label: 'Audit Logs', icon: ShieldAlert, permission: 'audit.read' },
      { to: '/compliance/notifications', label: 'Notifications', icon: Bell },
      { to: '/compliance/subscriptions', label: 'Subscriptions', icon: CreditCard, permission: 'subscriptions.manage' }
    ]
  }
];

export function AppLayout() {
  const { user, logout, hasPermission } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [collapsed, setCollapsed] = useState(false);
  const [mobileOpen, setMobileOpen] = useState(false);

  const { data: unreadData } = useQuery({
    queryKey: ['notifications', 'unread-count'],
    queryFn: async () => {
      const res = await identityClient.get<PagedResult<NotificationItem>>('/notifications?unreadOnly=true&pageSize=5');
      return res.data;
    },
    enabled: Boolean(user),
    refetchInterval: 30000
  });

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  const breadcrumbs = location.pathname
    .split('/')
    .filter(Boolean)
    .map((segment) => segment.replace(/-/g, ' '));

  return (
    <div className="min-h-screen flex bg-slate-50 text-slate-900">
      {/* Sidebar */}
      <aside
        className={`${
          collapsed ? 'w-20' : 'w-64'
        } ${mobileOpen ? 'fixed inset-y-0 left-0 z-40 flex' : 'hidden md:flex'} flex-col bg-slate-900 text-slate-100 transition-all duration-200`}
      >
        <div className="h-16 flex items-center justify-between px-4 border-b border-slate-800">
          <Link to="/" className="flex items-center gap-2 font-bold text-white">
            <ShieldCheck className="h-6 w-6 text-indigo-400 shrink-0" />
            {!collapsed && <span className="tracking-tight">EFCP Enterprise</span>}
          </Link>
          <button
            type="button"
            onClick={() => setCollapsed((c) => !c)}
            className="hidden md:inline-flex p-1 rounded hover:bg-slate-800 text-slate-400"
            aria-label="Toggle sidebar"
          >
            {collapsed ? <ChevronRight className="h-4 w-4" /> : <ChevronLeft className="h-4 w-4" />}
          </button>
        </div>

        <nav className="flex-1 overflow-y-auto py-4 px-2 space-y-6">
          {NAV_SECTIONS.map((section) => {
            const visibleItems = section.items.filter((i) => !i.permission || hasPermission(i.permission));
            if (visibleItems.length === 0) return null;

            return (
              <div key={section.title}>
                {!collapsed && (
                  <p className="px-3 mb-2 text-xs font-semibold uppercase tracking-wider text-slate-400">
                    {section.title}
                  </p>
                )}
                <div className="space-y-1">
                  {visibleItems.map((item) => {
                    const Icon = item.icon;
                    return (
                      <NavLink
                        key={item.to}
                        to={item.to}
                        end={item.to === '/' || item.to === '/org'}
                        onClick={() => setMobileOpen(false)}
                        className={({ isActive }) =>
                          `flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition ${
                            isActive
                              ? 'bg-indigo-600 text-white'
                              : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                          }`
                        }
                      >
                        <Icon className="h-4 w-4 shrink-0" />
                        {!collapsed && <span>{item.label}</span>}
                      </NavLink>
                    );
                  })}
                </div>
              </div>
            );
          })}
        </nav>
      </aside>

      {/* Main Content */}
      <div className="flex-1 flex flex-col min-w-0">
        <header className="h-16 bg-white border-b border-slate-200 px-4 md:px-6 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setMobileOpen((o) => !o)}
              className="md:hidden p-2 rounded-lg hover:bg-slate-100"
              aria-label="Open navigation"
            >
              <Menu className="h-5 w-5" />
            </button>
            <div className="text-sm text-slate-500 flex items-center gap-2">
              <span className="font-semibold text-slate-800 uppercase text-xs px-2 py-0.5 rounded bg-indigo-50 text-indigo-700">
                {user?.tenantSlug}
              </span>
              <span className="hidden sm:inline">/</span>
              <span className="hidden sm:inline capitalize">
                {breadcrumbs.length > 0 ? breadcrumbs.join(' / ') : 'Finance Dashboard'}
              </span>
            </div>
          </div>

          <div className="flex items-center gap-4">
            <Link
              to="/compliance/notifications"
              className="relative p-2 rounded-lg hover:bg-slate-100 text-slate-600"
              aria-label="Notifications"
            >
              <Bell className="h-5 w-5" />
              {(unreadData?.totalCount ?? 0) > 0 && (
                <span className="absolute -top-0.5 -right-0.5 h-4 min-w-4 px-1 rounded-full bg-rose-600 text-white text-[10px] font-bold flex items-center justify-center">
                  {unreadData!.totalCount}
                </span>
              )}
            </Link>

            <div className="flex items-center gap-3 border-l border-slate-200 pl-4">
              <div className="text-right hidden sm:block">
                <p className="text-sm font-medium text-slate-900">{user?.fullName}</p>
                <p className="text-xs text-slate-500">{user?.roles.join(', ')}</p>
              </div>
              <button
                type="button"
                onClick={handleLogout}
                className="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-100"
              >
                <LogOut className="h-3.5 w-3.5" />
                Sign out
              </button>
            </div>
          </div>
        </header>

        <main className="flex-1 p-4 md:p-6 max-w-7xl w-full mx-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
