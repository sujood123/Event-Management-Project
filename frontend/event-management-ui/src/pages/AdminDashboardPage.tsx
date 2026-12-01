import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Calendar, Ticket, Users, XCircle } from 'lucide-react';
import { extractApiError } from '../api/client';
import { dashboardsApi } from '../api/dashboardsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, LoadingSpinner } from '../components/ui/Feedback';
import { StatCard } from '../components/ui/StatCard';
import { RoleBadge } from '../components/ui/StatusBadge';
import type { AdminDashboardData } from '../types';

export function AdminDashboardPage() {
  const [data, setData] = useState<AdminDashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    dashboardsApi
      .getAdminDashboard()
      .then(setData)
      .catch((err) => setError(extractApiError(err, 'Failed to load system dashboard.')))
      .finally(() => setLoading(false));
  }, []);

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">Super Admin Dashboard</h1>
            <p className="text-sm text-slate-500">
              System-wide overview across users, events, and bookings.
            </p>
          </div>
          <div className="flex gap-2">
            <Link
              to="/admin/users"
              className="px-4 py-2 rounded-xl border border-slate-300 bg-white text-sm font-semibold text-slate-700 hover:bg-slate-50"
            >
              Manage Users
            </Link>
            <Link
              to="/reports"
              className="px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
            >
              View Reports
            </Link>
          </div>
        </div>

        {error && <AlertBanner variant="error" message={error} />}

        {loading || !data ? (
          <LoadingSpinner label="Loading admin dashboard..." />
        ) : (
          <>
            <div className="grid sm:grid-cols-2 lg:grid-cols-5 gap-4">
              <StatCard
                title="Total Users"
                value={data.totalUsers}
                icon={<Users className="w-5 h-5" />}
                accentClass="bg-purple-50 text-purple-600"
              />
              <StatCard
                title="Total Events"
                value={data.totalEvents}
                icon={<Calendar className="w-5 h-5" />}
              />
              <StatCard
                title="Total Bookings"
                value={data.totalBookings}
                icon={<Ticket className="w-5 h-5" />}
                accentClass="bg-sky-50 text-sky-600"
              />
              <StatCard
                title="Upcoming Events"
                value={data.upcomingEvents}
                icon={<Calendar className="w-5 h-5" />}
                accentClass="bg-emerald-50 text-emerald-600"
              />
              <StatCard
                title="Cancelled Events"
                value={data.cancelledEvents}
                icon={<XCircle className="w-5 h-5" />}
                accentClass="bg-rose-50 text-rose-600"
              />
            </div>

            <div className="grid md:grid-cols-2 gap-6">
              <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
                <h2 className="text-base font-bold text-slate-900">User Role Distribution</h2>
                <div className="space-y-3">
                  {data.roleDistribution.map((entry) => (
                    <div key={entry.role} className="flex items-center justify-between text-sm">
                      <RoleBadge role={entry.role} />
                      <span className="font-semibold text-slate-900">{entry.count} users</span>
                    </div>
                  ))}
                </div>
              </div>

              <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
                <h2 className="text-base font-bold text-slate-900">Event Status Breakdown</h2>
                <div className="space-y-3 text-sm">
                  <div className="flex justify-between">
                    <span className="text-slate-600">Published</span>
                    <span className="font-semibold text-emerald-700">{data.publishedEvents}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Draft</span>
                    <span className="font-semibold text-slate-700">{data.draftEvents}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Cancelled</span>
                    <span className="font-semibold text-rose-700">{data.cancelledEvents}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Completed</span>
                    <span className="font-semibold text-indigo-700">{data.completedEvents}</span>
                  </div>
                </div>
              </div>
            </div>
          </>
        )}
      </div>
    </DashboardLayout>
  );
}
