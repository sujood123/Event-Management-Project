import { useEffect, useState, type ReactNode } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import {
  BarChart3,
  Bell,
  Calendar,
  CalendarPlus,
  ClipboardList,
  Compass,
  FolderKanban,
  LayoutDashboard,
  LogOut,
  Menu,
  ShieldCheck,
  Ticket,
  UserCircle,
  Users,
  X,
} from 'lucide-react';
import { notificationsApi } from '../../api/notificationsApi';
import { getDashboardPathForRoles, useAuth } from '../../context/AuthContext';
import { RoleBadge } from '../ui/StatusBadge';

interface NavItem {
  to: string;
  label: string;
  icon: ReactNode;
  badge?: number;
}

export function DashboardLayout({ children }: { children: ReactNode }) {
  const { user, logout, hasRole } = useAuth();
  const navigate = useNavigate();
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    let active = true;
    if (user) {
      notificationsApi
        .getUnreadCount()
        .then((count) => {
          if (active) setUnreadCount(count);
        })
        .catch(() => {});
    }
    return () => {
      active = false;
    };
  }, [user]);

  const isAdmin = hasRole('SuperAdmin');
  const isOrganiser = hasRole('EventOrganiser');

  const navItems: NavItem[] = [
    {
      to: user ? getDashboardPathForRoles(user.roles) : '/dashboard',
      label: 'Dashboard',
      icon: <LayoutDashboard className="w-4 h-4" />,
    },
    {
      to: '/events',
      label: 'Browse Events',
      icon: <Compass className="w-4 h-4" />,
    },
    {
      to: '/my-bookings',
      label: 'My Bookings',
      icon: <Ticket className="w-4 h-4" />,
    },
    {
      to: '/notifications',
      label: 'Notifications',
      icon: <Bell className="w-4 h-4" />,
      badge: unreadCount,
    },
  ];

  if (isOrganiser || isAdmin) {
    navItems.push(
      {
        to: '/events/new',
        label: 'Create Event',
        icon: <CalendarPlus className="w-4 h-4" />,
      },
      {
        to: '/manage/events',
        label: 'Manage Events',
        icon: <FolderKanban className="w-4 h-4" />,
      },
      {
        to: '/manage/bookings',
        label: 'Event Bookings',
        icon: <ClipboardList className="w-4 h-4" />,
      },
      {
        to: '/reports',
        label: 'Reports',
        icon: <BarChart3 className="w-4 h-4" />,
      }
    );
  }

  if (isAdmin) {
    navItems.push({
      to: '/admin/users',
      label: 'User Management',
      icon: <Users className="w-4 h-4" />,
    });
  }

  navItems.push({
    to: '/profile',
    label: 'My Profile',
    icon: <UserCircle className="w-4 h-4" />,
  });

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  const sidebarContent = (
    <div className="flex flex-col h-full bg-slate-900 text-slate-200 border-r border-slate-800 w-64">
      <div className="h-16 px-5 flex items-center justify-between border-b border-slate-800">
        <Link to="/" className="flex items-center gap-2.5">
          <div className="p-2 rounded-xl bg-teal-600 text-white shadow-sm">
            <Calendar className="w-5 h-5" />
          </div>
          <span className="font-bold text-white tracking-tight">XYZ Events</span>
        </Link>
        <button
          type="button"
          onClick={() => setSidebarOpen(false)}
          className="lg:hidden text-slate-400 hover:text-white cursor-pointer"
          aria-label="Close sidebar"
        >
          <X className="w-5 h-5" />
        </button>
      </div>

      <nav className="flex-1 overflow-y-auto p-3 space-y-1">
        {navItems.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            onClick={() => setSidebarOpen(false)}
            className={({ isActive }) =>
              `flex items-center gap-3 px-3.5 py-2.5 rounded-xl text-sm font-medium transition-colors ${
                isActive
                  ? 'bg-teal-500/15 text-teal-300 border border-teal-500/30'
                  : 'text-slate-300 hover:bg-slate-800 hover:text-white'
              }`
            }
          >
            {item.icon}
            <span className="flex-1">{item.label}</span>
            {item.badge !== undefined && item.badge > 0 && (
              <span className="px-2 py-0.5 rounded-full bg-teal-500 text-slate-950 text-[10px] font-bold">
                {item.badge}
              </span>
            )}
          </NavLink>
        ))}
      </nav>

      {user && (
        <div className="p-4 border-t border-slate-800 space-y-3">
          <div className="space-y-1">
            <p className="text-sm font-semibold text-white truncate">{user.fullName}</p>
            <p className="text-xs text-slate-400 truncate">{user.email}</p>
            <div className="flex flex-wrap gap-1 pt-1">
              {user.roles.map((r) => (
                <RoleBadge key={r} role={r} />
              ))}
            </div>
          </div>
          <button
            type="button"
            onClick={handleLogout}
            className="w-full flex items-center justify-center gap-2 px-3 py-2 rounded-xl border border-slate-700 bg-slate-800/70 text-sm font-medium text-slate-200 hover:bg-rose-500/20 hover:text-rose-200 hover:border-rose-500/40 transition-colors cursor-pointer"
          >
            <LogOut className="w-4 h-4" />
            Sign Out
          </button>
        </div>
      )}
    </div>
  );

  return (
    <div className="min-h-screen bg-slate-100 flex">
      {/* Desktop sidebar */}
      <aside className="hidden lg:block shrink-0">{sidebarContent}</aside>

      {/* Mobile drawer */}
      {sidebarOpen && (
        <div className="fixed inset-0 z-40 lg:hidden flex">
          <div
            className="fixed inset-0 bg-slate-900/40"
            onClick={() => setSidebarOpen(false)}
          />
          <div className="relative z-50">{sidebarContent}</div>
        </div>
      )}

      {/* Main area */}
      <div className="flex-1 flex flex-col min-w-0">
        <header className="h-16 bg-white border-b border-slate-200 px-4 sm:px-6 flex items-center justify-between">
          <button
            type="button"
            onClick={() => setSidebarOpen(true)}
            className="lg:hidden p-2 rounded-lg text-slate-600 hover:bg-slate-100 cursor-pointer"
            aria-label="Open menu"
          >
            <Menu className="w-5 h-5" />
          </button>

          <div className="hidden lg:flex items-center gap-2 text-xs font-medium text-slate-500">
            <ShieldCheck className="w-4 h-4 text-indigo-600" />
            <span>XYZ Events Pvt. Ltd. — Event Management Portal</span>
          </div>

          <div className="flex items-center gap-3 ml-auto">
            <Link
              to="/notifications"
              className="relative p-2 rounded-xl text-slate-500 hover:bg-slate-100 hover:text-slate-900"
              aria-label="Notifications"
            >
              <Bell className="w-5 h-5" />
              {unreadCount > 0 && (
                <span className="absolute -top-0.5 -right-0.5 min-w-4 h-4 px-1 rounded-full bg-indigo-600 text-white text-[10px] font-bold flex items-center justify-center">
                  {unreadCount > 99 ? '99+' : unreadCount}
                </span>
              )}
            </Link>
            <Link
              to="/profile"
              className="flex items-center gap-2 text-sm font-medium text-slate-700 hover:text-indigo-600"
            >
              <UserCircle className="w-5 h-5 text-slate-400" />
              <span className="hidden sm:inline">{user?.fullName}</span>
            </Link>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 lg:p-8 max-w-7xl w-full mx-auto">{children}</main>
      </div>
    </div>
  );
}
