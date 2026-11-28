import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export function ProtectedRoute({ requiredPermission }: { requiredPermission?: string }) {
  const { isAuthenticated, hasPermission } = useAuth();

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  if (requiredPermission && !hasPermission(requiredPermission)) {
    return (
      <div className="rounded-xl border border-rose-200 bg-rose-50 p-6 text-rose-800">
        <h2 className="text-lg font-semibold">Access Denied</h2>
        <p className="mt-1 text-sm">
          Missing required permission: <code className="font-mono">{requiredPermission}</code>
        </p>
      </div>
    );
  }

  return <Outlet />;
}
