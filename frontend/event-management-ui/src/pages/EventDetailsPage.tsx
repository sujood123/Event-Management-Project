import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Calendar, Clock, Edit3, MapPin, Ticket, User, Users } from 'lucide-react';
import { bookingsApi } from '../api/bookingsApi';
import { extractApiError } from '../api/client';
import { eventsApi } from '../api/eventsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { PublicNavbar } from '../components/layout/PublicNavbar';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { AlertBanner, LoadingSpinner } from '../components/ui/Feedback';
import { BookingStatusBadge, EventStatusBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { BookingStatus, type BookingItem, type EventItem } from '../types';
import { formatDate, formatDateTime, formatPrice, formatTimeSpan } from '../utils/formatters';

export function EventDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAuthenticated, user, hasRole } = useAuth();

  const [event, setEvent] = useState<EventItem | null>(null);
  const [myBooking, setMyBooking] = useState<BookingItem | null>(null);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState(false);
  const [confirmCancelOpen, setConfirmCancelOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    if (!id) return;
    setLoading(true);
    setError(null);
    try {
      const ev = await eventsApi.getEventById(id);
      setEvent(ev);
      if (isAuthenticated) {
        const activeBooking = await bookingsApi.getMyActiveBookingForEvent(id);
        setMyBooking(activeBooking);
      } else {
        setMyBooking(null);
      }
    } catch (err) {
      setError(extractApiError(err, 'Unable to load event details.'));
    } finally {
      setLoading(false);
    }
  }, [id, isAuthenticated]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleBook = async () => {
    if (!id) return;
    if (!isAuthenticated) {
      navigate('/login');
      return;
    }
    setActionLoading(true);
    setError(null);
    setSuccess(null);
    try {
      const booking = await bookingsApi.createBooking(id);
      setMyBooking(booking);
      setSuccess(
        booking.status === BookingStatus.Confirmed
          ? `Seat confirmed! Reference: ${booking.bookingReference}`
          : `Event is full—added to waitlist at position #${booking.waitlistPosition} (Ref: ${booking.bookingReference}).`
      );
      await loadData();
    } catch (err) {
      setError(extractApiError(err, 'Booking failed.'));
    } finally {
      setActionLoading(false);
    }
  };

  const handleCancelBooking = async () => {
    if (!myBooking) return;
    setActionLoading(true);
    setError(null);
    setSuccess(null);
    try {
      await bookingsApi.cancelBooking(myBooking.id);
      setConfirmCancelOpen(false);
      setMyBooking(null);
      setSuccess('Your booking has been cancelled.');
      await loadData();
    } catch (err) {
      setError(extractApiError(err, 'Failed to cancel booking.'));
    } finally {
      setActionLoading(false);
    }
  };

  const wrap = (content: ReactNode) =>
    isAuthenticated ? (
      <DashboardLayout>{content}</DashboardLayout>
    ) : (
      <div className="min-h-screen bg-slate-50 flex flex-col">
        <PublicNavbar />
        <main className="max-w-5xl w-full mx-auto px-4 sm:px-6 lg:px-8 py-8 flex-1">{content}</main>
      </div>
    );

  if (loading) return wrap(<LoadingSpinner label="Loading event details..." />);

  if (!event) {
    return wrap(
      <div className="space-y-4">
        {error && <AlertBanner variant="error" message={error} />}
        <Link to="/events" className="inline-flex items-center gap-1.5 text-sm text-indigo-600 font-medium">
          <ArrowLeft className="w-4 h-4" />
          Back to Events
        </Link>
      </div>
    );
  }

  const canEdit =
    hasRole('SuperAdmin') || (hasRole('EventOrganiser') && user?.id === event.organiserId);
  const utilisationPct = Math.min(
    100,
    Math.round((event.currentRegistrationCount / Math.max(1, event.maxCapacity)) * 100)
  );

  return wrap(
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-4">
        <Link
          to="/events"
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-indigo-600"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Events
        </Link>

        {canEdit && (
          <Link
            to={`/events/${event.id}/edit`}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-slate-300 bg-white text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            <Edit3 className="w-4 h-4" />
            Edit Event
          </Link>
        )}
      </div>

      {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}
      {success && <AlertBanner variant="success" message={success} onDismiss={() => setSuccess(null)} />}

      <div className="bg-white rounded-2xl border border-slate-200 overflow-hidden shadow-xs">
        {event.imageUrl && (
          <img
            src={event.imageUrl}
            alt={event.title}
            className="w-full h-64 object-cover border-b border-slate-200"
          />
        )}

        <div className="p-6 sm:p-8 grid lg:grid-cols-3 gap-8">
          <div className="lg:col-span-2 space-y-5">
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-xs font-semibold text-indigo-600 bg-indigo-50 px-3 py-1 rounded-full">
                {event.categoryName}
              </span>
              <EventStatusBadge status={event.status} />
            </div>

            <h1 className="text-3xl font-bold text-slate-900">{event.title}</h1>
            <p className="text-slate-600 whitespace-pre-line leading-relaxed">{event.description}</p>

            <div className="grid sm:grid-cols-2 gap-4 pt-4 border-t border-slate-100 text-sm text-slate-700">
              <div className="flex items-start gap-3">
                <Calendar className="w-5 h-5 text-indigo-600 shrink-0 mt-0.5" />
                <div>
                  <p className="font-semibold text-slate-900">Event Date</p>
                  <p className="text-slate-600">{formatDate(event.eventDate)}</p>
                </div>
              </div>
              <div className="flex items-start gap-3">
                <Clock className="w-5 h-5 text-indigo-600 shrink-0 mt-0.5" />
                <div>
                  <p className="font-semibold text-slate-900">Time</p>
                  <p className="text-slate-600">
                    {formatTimeSpan(event.startTime)} – {formatTimeSpan(event.endTime)}
                  </p>
                </div>
              </div>
              <div className="flex items-start gap-3">
                <MapPin className="w-5 h-5 text-indigo-600 shrink-0 mt-0.5" />
                <div>
                  <p className="font-semibold text-slate-900">Venue</p>
                  <p className="text-slate-600">{event.venue}</p>
                </div>
              </div>
              <div className="flex items-start gap-3">
                <User className="w-5 h-5 text-indigo-600 shrink-0 mt-0.5" />
                <div>
                  <p className="font-semibold text-slate-900">Organiser</p>
                  <p className="text-slate-600">{event.organiserName}</p>
                </div>
              </div>
            </div>
          </div>

          {/* Registration Sidebar Card */}
          <div className="rounded-2xl border border-slate-200 bg-slate-50 p-6 space-y-5 h-fit">
            <div className="flex items-center justify-between border-b border-slate-200 pb-4">
              <span className="text-sm font-semibold text-slate-700">Ticket Price</span>
              <span className="text-2xl font-bold text-indigo-700">{formatPrice(event.price)}</span>
            </div>

            <div className="space-y-2">
              <div className="flex items-center justify-between text-sm">
                <span className="font-semibold text-slate-800 flex items-center gap-1.5">
                  <Users className="w-4 h-4 text-indigo-600" />
                  Seat Capacity
                </span>
                <span className="font-bold text-slate-900">
                  {event.currentRegistrationCount} / {event.maxCapacity}
                </span>
              </div>
              <div className="h-2.5 w-full bg-slate-200 rounded-full overflow-hidden">
                <div
                  className="h-full bg-indigo-600 rounded-full transition-all"
                  style={{ width: `${utilisationPct}%` }}
                />
              </div>
              <div className="flex justify-between text-xs text-slate-500">
                <span>{event.availableSeats} seats available</span>
                <span>{event.waitlistCount} waitlisted</span>
              </div>
            </div>

            <div className="text-xs text-slate-600 border-t border-slate-200 pt-4 space-y-1">
              <p className="font-semibold text-slate-800">Registration Deadline</p>
              <p>{formatDateTime(event.registrationDeadline)}</p>
            </div>

            {myBooking ? (
              <div className="rounded-xl bg-white border border-slate-200 p-4 space-y-3">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-semibold text-slate-500 flex items-center gap-1">
                    <Ticket className="w-4 h-4 text-indigo-600" />
                    Your Status
                  </span>
                  <BookingStatusBadge
                    status={myBooking.status}
                    waitlistPosition={myBooking.waitlistPosition}
                  />
                </div>
                <p className="text-xs text-slate-600">
                  Ref: <span className="font-mono font-semibold">{myBooking.bookingReference}</span>
                </p>
                {event.isRegistrationOpen && (
                  <button
                    type="button"
                    disabled={actionLoading}
                    onClick={() => setConfirmCancelOpen(true)}
                    className="w-full py-2 rounded-xl border border-rose-300 text-rose-700 text-sm font-semibold hover:bg-rose-50 cursor-pointer"
                  >
                    Cancel Registration
                  </button>
                )}
              </div>
            ) : event.isRegistrationOpen ? (
              <button
                type="button"
                disabled={actionLoading}
                onClick={handleBook}
                className="w-full py-3 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
              >
                {actionLoading
                  ? 'Processing...'
                  : event.availableSeats > 0
                  ? 'Book My Seat'
                  : 'Join Waitlist'}
              </button>
            ) : (
              <div className="rounded-xl bg-slate-100 px-4 py-3 text-xs font-medium text-slate-600 text-center">
                Registration is currently closed for this event.
              </div>
            )}
          </div>
        </div>
      </div>

      <ConfirmDialog
        open={confirmCancelOpen}
        title="Cancel Booking"
        message="Are you sure you want to cancel your registration? If someone is on the waitlist, your seat will automatically be offered to them."
        confirmLabel="Yes, Cancel Booking"
        isSubmitting={actionLoading}
        onConfirm={handleCancelBooking}
        onCancel={() => setConfirmCancelOpen(false)}
      />
    </div>
  );
}
