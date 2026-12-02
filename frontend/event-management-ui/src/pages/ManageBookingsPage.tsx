import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Search } from 'lucide-react';
import { bookingsApi } from '../api/bookingsApi';
import { extractApiError } from '../api/client';
import { eventsApi } from '../api/eventsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { Pagination } from '../components/ui/Pagination';
import { BookingStatusBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';
import {
  AttendanceStatus,
  BookingStatus,
  type BookingItem,
  type EventItem,
  type PagedResult,
} from '../types';
import { formatDateTime } from '../utils/formatters';

export function ManageBookingsPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('SuperAdmin');

  const [events, setEvents] = useState<EventItem[]>([]);
  const [selectedEventId, setSelectedEventId] = useState('');
  const [statusFilter, setStatusFilter] = useState<BookingStatus | ''>('');
  const [search, setSearch] = useState('');
  const [pageNumber, setPageNumber] = useState(1);

  const [data, setData] = useState<PagedResult<BookingItem> | null>(null);
  const [waitlist, setWaitlist] = useState<BookingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [cancelTarget, setCancelTarget] = useState<BookingItem | null>(null);
  const [cancelling, setCancelling] = useState(false);

  useEffect(() => {
    eventsApi
      .getEvents({ myEventsOnly: !isAdmin, timeframe: 'all', pageSize: 100 })
      .then((res) => setEvents(res.items))
      .catch(() => {});
  }, [isAdmin]);

  const loadBookings = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await bookingsApi.getBookings({
        eventId: selectedEventId || undefined,
        status: statusFilter,
        search: search.trim() || undefined,
        pageNumber,
        pageSize: 10,
      });
      setData(res);

      if (selectedEventId) {
        const wl = await bookingsApi.getEventWaitlist(selectedEventId);
        setWaitlist(wl);
      } else {
        setWaitlist([]);
      }
    } catch (err) {
      setError(extractApiError(err, 'Failed to load bookings.'));
    } finally {
      setLoading(false);
    }
  }, [selectedEventId, statusFilter, search, pageNumber]);

  useEffect(() => {
    loadBookings();
  }, [loadBookings]);

  const handleConfirmCancel = async () => {
    if (!cancelTarget) return;
    setCancelling(true);
    setError(null);
    try {
      await bookingsApi.cancelBooking(cancelTarget.id);
      setSuccess(`Booking ${cancelTarget.bookingReference} cancelled.`);
      setCancelTarget(null);
      await loadBookings();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setCancelling(false);
    }
  };

  const handleAttendanceChange = async (bookingId: string, status: AttendanceStatus) => {
    setError(null);
    setSuccess(null);
    try {
      await bookingsApi.updateAttendance(bookingId, status);
      setSuccess('Attendance updated.');
      await loadBookings();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Booking &amp; Waitlist Management</h1>
          <p className="text-sm text-slate-500">
            {isAdmin
              ? 'Track participant registrations, search references, and inspect event waitlists across all events.'
              : 'Showing participant registrations for events you organise. View seats you personally booked under My Bookings.'}
          </p>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-4 grid sm:grid-cols-3 gap-3">
          <div className="relative">
            <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
            <input
              type="text"
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPageNumber(1);
              }}
              placeholder="Search name, email, or ref..."
              className="w-full rounded-xl border border-slate-300 pl-9 pr-3 py-2 text-sm"
            />
          </div>

          <select
            value={selectedEventId}
            onChange={(e) => {
              setSelectedEventId(e.target.value);
              setPageNumber(1);
            }}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white"
          >
            <option value="">All Events</option>
            {events.map((ev) => (
              <option key={ev.id} value={ev.id}>
                {ev.title}
              </option>
            ))}
          </select>

          <select
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value === '' ? '' : (Number(e.target.value) as BookingStatus));
              setPageNumber(1);
            }}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white"
          >
            <option value="">All Booking Statuses</option>
            <option value={BookingStatus.Confirmed}>Confirmed</option>
            <option value={BookingStatus.Waitlisted}>Waitlisted</option>
            <option value={BookingStatus.Cancelled}>Cancelled</option>
          </select>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}
        {success && <AlertBanner variant="success" message={success} onDismiss={() => setSuccess(null)} />}

        {selectedEventId && waitlist.length > 0 && (
          <div className="bg-amber-50/70 border border-amber-200 rounded-2xl p-5 space-y-2">
            <h2 className="text-sm font-bold text-amber-900">
              Active Waitlist Queue ({waitlist.length})
            </h2>
            <div className="flex flex-wrap gap-2">
              {waitlist.map((w) => (
                <span
                  key={w.id}
                  className="px-3 py-1 rounded-full bg-white border border-amber-200 text-xs font-medium text-amber-900"
                >
                  #{w.waitlistPosition} {w.participantName} ({w.bookingReference})
                </span>
              ))}
            </div>
          </div>
        )}

        {loading ? (
          <LoadingSpinner label="Loading bookings..." />
        ) : !data || data.items.length === 0 ? (
          <EmptyState
            title="No bookings found for your organised events"
            description={
              isAdmin
                ? 'Adjust the event, status, or search filter.'
                : 'This page lists attendees registered for events you created. To view seats you booked as a participant, open My Bookings.'
            }
            action={
              !isAdmin ? (
                <Link
                  to="/my-bookings"
                  className="px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
                >
                  Go to My Bookings
                </Link>
              ) : undefined
            }
          />
        ) : (
          <div className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4">
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                  <tr>
                    <th className="py-3 pr-4">Participant</th>
                    <th className="py-3 pr-4">Event</th>
                    <th className="py-3 pr-4">Reference</th>
                    <th className="py-3 pr-4">Booked At</th>
                    <th className="py-3 pr-4">Status</th>
                    <th className="py-3 pr-4">Attendance</th>
                    <th className="py-3 text-right">Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {data.items.map((b) => (
                    <tr key={b.id} className="hover:bg-slate-50">
                      <td className="py-3 pr-4">
                        <p className="font-semibold text-slate-900">{b.participantName}</p>
                        <p className="text-xs text-slate-500">{b.participantEmail}</p>
                      </td>
                      <td className="py-3 pr-4 text-slate-700">{b.eventTitle}</td>
                      <td className="py-3 pr-4 font-mono text-xs text-slate-600">{b.bookingReference}</td>
                      <td className="py-3 pr-4 text-xs text-slate-500">{formatDateTime(b.bookedAt)}</td>
                      <td className="py-3 pr-4">
                        <BookingStatusBadge status={b.status} waitlistPosition={b.waitlistPosition} />
                      </td>
                      <td className="py-3 pr-4">
                        {b.status === BookingStatus.Confirmed ? (
                          <select
                            value={b.attendanceStatus}
                            onChange={(e) =>
                              handleAttendanceChange(b.id, Number(e.target.value) as AttendanceStatus)
                            }
                            className="rounded-lg border border-slate-300 px-2 py-1 text-xs bg-white"
                          >
                            <option value={AttendanceStatus.Pending}>Pending</option>
                            <option value={AttendanceStatus.Present}>Present</option>
                            <option value={AttendanceStatus.Absent}>Absent</option>
                          </select>
                        ) : (
                          <span className="text-xs text-slate-400">—</span>
                        )}
                      </td>
                      <td className="py-3 text-right">
                        {b.status !== BookingStatus.Cancelled && (
                          <button
                            type="button"
                            onClick={() => setCancelTarget(b)}
                            className="px-3 py-1.5 rounded-lg border border-rose-200 text-rose-700 text-xs font-semibold hover:bg-rose-50 cursor-pointer"
                          >
                            Cancel
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <Pagination
              pageNumber={data.pageNumber}
              totalPages={data.totalPages}
              totalCount={data.totalCount}
              onPageChange={setPageNumber}
            />
          </div>
        )}
      </div>

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        title="Cancel Participant Booking"
        message={`Cancel booking ${cancelTarget?.bookingReference} for ${cancelTarget?.participantName}?`}
        confirmLabel="Cancel Booking"
        isSubmitting={cancelling}
        onConfirm={handleConfirmCancel}
        onCancel={() => setCancelTarget(null)}
      />
    </DashboardLayout>
  );
}
