import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { extractApiError } from '../api/client';
import { bookingsApi } from '../api/bookingsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { Pagination } from '../components/ui/Pagination';
import { BookingStatusBadge } from '../components/ui/StatusBadge';
import { BookingStatus, EventStatus, type BookingItem, type PagedResult } from '../types';
import { formatDate, formatPrice, formatTimeSpan } from '../utils/formatters';

export function MyBookingsPage() {
  const [data, setData] = useState<PagedResult<BookingItem> | null>(null);
  const [statusFilter, setStatusFilter] = useState<BookingStatus | ''>('');
  const [timeframe, setTimeframe] = useState<'all' | 'upcoming' | 'past'>('all');
  const [pageNumber, setPageNumber] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [cancelTarget, setCancelTarget] = useState<BookingItem | null>(null);
  const [cancelling, setCancelling] = useState(false);

  const loadBookings = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await bookingsApi.getMyBookings({
        status: statusFilter,
        timeframe,
        pageNumber,
        pageSize: 10,
      });
      setData(res);
    } catch (err) {
      setError(extractApiError(err, 'Failed to load your bookings.'));
    } finally {
      setLoading(false);
    }
  }, [statusFilter, timeframe, pageNumber]);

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

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">My Bookings</h1>
            <p className="text-sm text-slate-500">
              View confirmed seats, waitlist positions, and past registrations.
            </p>
          </div>
          <div className="flex gap-2">
            <select
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value === '' ? '' : (Number(e.target.value) as BookingStatus));
                setPageNumber(1);
              }}
              className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white"
            >
              <option value="">All Statuses</option>
              <option value={BookingStatus.Confirmed}>Confirmed</option>
              <option value={BookingStatus.Waitlisted}>Waitlisted</option>
              <option value={BookingStatus.Cancelled}>Cancelled</option>
            </select>

            <select
              value={timeframe}
              onChange={(e) => {
                setTimeframe(e.target.value as 'all' | 'upcoming' | 'past');
                setPageNumber(1);
              }}
              className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white"
            >
              <option value="all">All Dates</option>
              <option value="upcoming">Upcoming</option>
              <option value="past">Past</option>
            </select>
          </div>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}
        {success && <AlertBanner variant="success" message={success} onDismiss={() => setSuccess(null)} />}

        {loading ? (
          <LoadingSpinner label="Loading booking history..." />
        ) : !data || data.items.length === 0 ? (
          <EmptyState
            title="No matching bookings"
            description="Browse events to reserve your seat or adjust your filters."
            action={
              <Link
                to="/events"
                className="px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
              >
                Browse Events
              </Link>
            }
          />
        ) : (
          <div className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4">
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                  <tr>
                    <th className="py-3 pr-4">Event</th>
                    <th className="py-3 pr-4">Reference</th>
                    <th className="py-3 pr-4">Date &amp; Venue</th>
                    <th className="py-3 pr-4">Status</th>
                    <th className="py-3 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {data.items.map((b) => (
                    <tr key={b.id} className="hover:bg-slate-50">
                      <td className="py-3 pr-4 font-semibold text-slate-900">
                        <Link to={`/events/${b.eventId}`} className="hover:text-indigo-600">
                          {b.eventTitle}
                        </Link>
                        <p className="text-xs text-slate-500">{formatPrice(b.eventPrice)}</p>
                      </td>
                      <td className="py-3 pr-4 font-mono text-xs text-slate-600">{b.bookingReference}</td>
                      <td className="py-3 pr-4 text-slate-600">
                        {formatDate(b.eventDate)} • {formatTimeSpan(b.startTime)}
                        <p className="text-xs text-slate-400">{b.venue}</p>
                      </td>
                      <td className="py-3 pr-4">
                        <BookingStatusBadge status={b.status} waitlistPosition={b.waitlistPosition} />
                      </td>
                      <td className="py-3 text-right">
                        {b.status !== BookingStatus.Cancelled &&
                          b.eventStatus === EventStatus.Published && (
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
        title="Cancel Booking"
        message={`Cancel registration ${cancelTarget?.bookingReference} for '${cancelTarget?.eventTitle}'?`}
        confirmLabel="Confirm Cancellation"
        isSubmitting={cancelling}
        onConfirm={handleConfirmCancel}
        onCancel={() => setCancelTarget(null)}
      />
    </DashboardLayout>
  );
}
