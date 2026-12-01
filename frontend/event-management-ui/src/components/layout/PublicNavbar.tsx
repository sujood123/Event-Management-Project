import { Link } from 'react-router-dom';
import { Calendar, LayoutDashboard, LogIn, UserPlus } from 'lucide-react';
import { getDashboardPathForRoles, useAuth } from '../../context/AuthContext';

export function PublicNavbar() {
  const { isAuthenticated, user } = useAuth();

  return (
    <header className="sticky top-0 z-30 bg-white/95 backdrop-blur border-b border-slate-200">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between">
        <Link to="/" className="flex items-center gap-2.5">
          <div className="p-2 rounded-xl bg-indigo-600 text-white">
            <Calendar className="w-5 h-5" />
          </div>
          <div>
            <span className="font-bold text-slate-900 tracking-tight">XYZ Events</span>
            <span className="hidden sm:inline-block ml-2 text-xs text-slate-500 font-medium">
              Pvt. Ltd.
            </span>
          </div>
        </Link>

        <nav className="flex items-center gap-2 sm:gap-4">
          <Link
            to="/events"
            className="text-sm font-medium text-slate-600 hover:text-indigo-600 px-3 py-2 rounded-lg"
          >
            Browse Events
          </Link>

          {isAuthenticated && user ? (
            <Link
              to={getDashboardPathForRoles(user.roles)}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700"
            >
              <LayoutDashboard className="w-4 h-4" />
              Dashboard
            </Link>
          ) : (
            <>
              <Link
                to="/login"
                className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-700 hover:text-indigo-600 px-3 py-2 rounded-lg"
              >
                <LogIn className="w-4 h-4" />
                Sign In
              </Link>
              <Link
                to="/register"
                className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700"
              >
                <UserPlus className="w-4 h-4" />
                Register
              </Link>
            </>
          )}
        </nav>
      </div>
    </header>
  );
}
