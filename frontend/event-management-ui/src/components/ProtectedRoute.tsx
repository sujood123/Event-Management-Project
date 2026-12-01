import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { getDashboardPathForRoles, useAuth } from '../context/AuthContext';
import type { UserRole } from '../types';
import { LoadingSpinner } from './ui/Feedback';

interface ProtectedRouteProps {
  allowedRoles?: UserRole[];
}

export function ProtectedRoute({ allowedRoles }: ProtectedRouteProps) {
  const { user, isAuthenticated, isLoading, hasRole } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-slate-50">
        <LoadingSpinner label="Verifying your session..." />
      </div>
    );
  }

  if (!isAuthenticated || !user) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (allowedRoles && allowedRoles.length > 0 && !hasRole(...allowedRoles)) {
    return <Navigate to={getDashboardPathForRoles(user.roles)} replace />;
  }

  return <Outlet />;
}
