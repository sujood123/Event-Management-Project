import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Calendar, CalendarPlus, Clock, Users } from 'lucide-react';
import { extractApiError } from '../api/client';
import { dashboardsApi } from '../api/dashboardsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { StatCard } from '../components/ui/StatCard';
import { EventStatusBadge } from '../components/ui/StatusBadge';
import type { OrganiserDashboardData } from '../types';
import { formatDate } from '../utils/formatters';

export function OrganiserDashboardPage() {
  const [data, setData] = useState<OrganiserDashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    dashboardsApi
      .getOrganiserDashboard()
      .then(setData)
      .catch((err) => setError(extractApiError(err, 'Failed to load organiser dashboard.')))
      .finally(() => setLoading(false));
  }, []);

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">Event Organiser Dashboard</h1>
            <p className="text-sm text-slate-500">
              Monitor your events, seat utilisation, and waitlist queues.
            </p>
          </div>
          <Link
            to="/events/new"
            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
          >
            <CalendarPlus className="w-4 h-4" />
            Create Event
          </Link>
        </div>

        {error && <AlertBanner variant="error" message={error} />}

        {loading || !data ? (
          <LoadingSpinner label="Loading organiser dashboard..." />
        ) : (
          <>
            <div className="grid sm:grid-cols-2 lg:grid-cols-5 gap-4">
              <StatCard
                title="Events Created"
                value={data.totalEventsCreated}
                icon={<Calendar className="w-5 h-5" />}
              />
              <StatCard
                title="Upcoming"
                value={data.upcomingEvents}
                icon={<Calendar className="w-5 h-5" />}
                accentClass="bg-emerald-50 text-emerald-600"
              />
              <StatCard
                title="Registrations"
                value={data.participantRegistrations}
                icon={<Users className="w-5 h-5" />}
                accentClass="bg-sky-50 text-sky-600"
              />
              <StatCard
                title="Available Seats"
                value={data.availableSeats}
                icon={<Users className="w-5 h-5" />}
                accentClass="bg-purple-50 text-purple-600"
              />
              <StatCard
                title="Waitlisted"
                value={data.waitlistedParticipants}
                icon={<Clock className="w-5 h-5" />}
                accentClass="bg-amber-50 text-amber-600"
              />
            </div>

            <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
              <div className="flex items-center justify-between">
                <h2 className="text-lg font-bold text-slate-900">Event-Wise Statistics</h2>
                <Link to="/manage/events" className="text-sm font-semibold text-indigo-600 hover:underline">
                  Manage All Events →
                </Link>
              </div>

              {data.eventStats.length === 0 ? (
                <EmptyState
                  title="No events created yet"
                  description="Create your first event to start collecting participant registrations."
                />
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-sm text-left">
                    <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                      <tr>
                        <th className="py-3 pr-4">Title</th>
                        <th className="py-3 pr-4">Date</th>
                        <th className="py-3 pr-4">Status</th>
                        <th className="py-3 pr-4">Capacity</th>
                        <th className="py-3 pr-4">Waitlist</th>
                        <th className="py-3 text-right">Actions</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {data.eventStats.map((ev) => (
                        <tr key={ev.id} className="hover:bg-slate-50">
                          <td className="py-3 pr-4 font-medium text-slate-900">{ev.title}</td>
                          <td className="py-3 pr-4 text-slate-600">{formatDate(ev.eventDate)}</td>
                          <td className="py-3 pr-4">
                            <EventStatusBadge status={ev.status} />
                          </td>
                          <td className="py-3 pr-4 text-slate-700">
                            {ev.currentRegistrationCount} / {ev.maxCapacity}
                          </td>
                          <td className="py-3 pr-4 text-slate-700">{ev.waitlistCount}</td>
                          <td className="py-3 text-right space-x-3">
                            <Link
                              to={`/events/${ev.id}/edit`}
                              className="text-indigo-600 font-medium hover:underline"
                            >
                              Edit
                            </Link>
                            <Link
                              to={`/events/${ev.id}`}
                              className="text-slate-600 font-medium hover:underline"
                            >
                              View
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
