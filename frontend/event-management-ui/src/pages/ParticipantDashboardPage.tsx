import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Bell, CalendarCheck, Clock, Ticket, XCircle } from 'lucide-react';
import { extractApiError } from '../api/client';
import { dashboardsApi } from '../api/dashboardsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { StatCard } from '../components/ui/StatCard';
import { BookingStatusBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';
import type { ParticipantDashboardData } from '../types';
import { formatDate, formatTimeSpan } from '../utils/formatters';

export function ParticipantDashboardPage() {
  const { user } = useAuth();
  const [data, setData] = useState<ParticipantDashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    dashboardsApi
      .getParticipantDashboard()
      .then(setData)
      .catch((err) => setError(extractApiError(err, 'Failed to load your dashboard.')))
      .finally(() => setLoading(false));
  }, []);

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">
              Welcome back, {user?.fullName}
            </h1>
            <p className="text-sm text-slate-500">
              Track your upcoming registrations, waitlist positions, and notifications.
            </p>
          </div>
          <Link
            to="/events"
            className="inline-flex items-center justify-center px-4 py-2.5 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
          >
            Browse Events
          </Link>
        </div>

        {error && <AlertBanner variant="error" message={error} />}

        {loading || !data ? (
          <LoadingSpinner label="Loading your dashboard..." />
        ) : (
          <>
            <div className="grid sm:grid-cols-2 lg:grid-cols-5 gap-4">
              <StatCard
                title="Upcoming Registered"
                value={data.upcomingRegisteredCount}
                icon={<CalendarCheck className="w-5 h-5" />}
                accentClass="bg-emerald-50 text-emerald-600"
              />
              <StatCard
                title="Waitlisted"
                value={data.waitlistedCount}
                icon={<Clock className="w-5 h-5" />}
                accentClass="bg-amber-50 text-amber-600"
              />
              <StatCard
                title="Total Bookings"
                value={data.totalBookingsCount}
                icon={<Ticket className="w-5 h-5" />}
                accentClass="bg-indigo-50 text-indigo-600"
              />
              <StatCard
                title="Cancelled"
                value={data.cancelledCount}
                icon={<XCircle className="w-5 h-5" />}
                accentClass="bg-rose-50 text-rose-600"
              />
              <Link to="/notifications" className="block">
                <StatCard
                  title="Unread Alerts"
                  value={data.unreadNotificationsCount}
                  icon={<Bell className="w-5 h-5" />}
                  accentClass="bg-purple-50 text-purple-600"
                />
              </Link>
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
              <div className="flex items-center justify-between">
                <h2 className="text-lg font-bold text-slate-900">Recent Bookings</h2>
                <Link to="/my-bookings" className="text-sm font-semibold text-indigo-600 hover:underline">
                  View All →
                </Link>
              </div>

              {data.recentBookings.length === 0 ? (
                <EmptyState
                  title="No bookings yet"
                  description="Explore upcoming EMS Pvt. Ltd. events and reserve your seat in seconds."
                  action={
                    <Link
                      to="/events"
                      className="px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
                    >
                      Find Events
                    </Link>
                  }
                />
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-sm text-left">
                    <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                      <tr>
                        <th className="py-3 pr-4">Event</th>
                        <th className="py-3 pr-4">Reference</th>
                        <th className="py-3 pr-4">Schedule</th>
                        <th className="py-3 pr-4">Status</th>
                        <th className="py-3 text-right">Action</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {data.recentBookings.map((b) => (
                        <tr key={b.id} className="hover:bg-slate-50">
                          <td className="py-3 pr-4 font-medium text-slate-900">{b.eventTitle}</td>
                          <td className="py-3 pr-4 font-mono text-xs text-slate-600">
                            {b.bookingReference}
                          </td>
                          <td className="py-3 pr-4 text-slate-600">
                            {formatDate(b.eventDate)} • {formatTimeSpan(b.startTime)}
                          </td>
                          <td className="py-3 pr-4">
                            <BookingStatusBadge
                              status={b.status}
                              waitlistPosition={b.waitlistPosition}
                            />
                          </td>
                          <td className="py-3 text-right">
                            <Link
                              to={`/events/${b.eventId}`}
                              className="text-indigo-600 font-medium hover:underline"
                            >
                              View Event
                            </Link>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </>
        )}
      </div>
    </DashboardLayout>
  );
}
