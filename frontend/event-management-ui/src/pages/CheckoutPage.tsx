import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  Calendar,
  CheckCircle2,
  CreditCard,
  Lock,
  MapPin,
  Smartphone,
  Wallet,
} from 'lucide-react';
import { bookingsApi } from '../api/bookingsApi';
import { extractApiError } from '../api/client';
import { eventsApi } from '../api/eventsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, LoadingSpinner } from '../components/ui/Feedback';
import { BookingStatusBadge } from '../components/ui/StatusBadge';
import { BookingStatus, type BookingItem, type EventItem } from '../types';
import { formatDate, formatPrice, formatTimeSpan } from '../utils/formatters';

type PaymentMethod = 'wallet' | 'upi' | 'card';

const INITIAL_WALLET_BALANCE = 25000;

export function CheckoutPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [event, setEvent] = useState<EventItem | null>(null);
  const [existingBooking, setExistingBooking] = useState<BookingItem | null>(null);
  const [confirmedBooking, setConfirmedBooking] = useState<BookingItem | null>(null);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('wallet');
  const [upiId, setUpiId] = useState('participant@okaxis');
  const [cardNumber, setCardNumber] = useState('4532 8910 2345 6789');
  const [cardExpiry, setCardExpiry] = useState('08/29');
  const [cardCvv, setCardCvv] = useState('428');
  const [txnId] = useState(() => `TXN-${Math.random().toString(36).slice(2, 10).toUpperCase()}`);

  useEffect(() => {
    if (!id) return;
    let active = true;

    Promise.all([
      eventsApi.getEventById(id),
      bookingsApi.getMyActiveBookingForEvent(id),
    ])
      .then(([ev, activeBooking]) => {
        if (!active) return;
        setEvent(ev);
        setExistingBooking(activeBooking);
      })
      .catch((err) => {
        if (active) setError(extractApiError(err, 'Unable to load checkout details.'));
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [id]);

  const handlePayAndBook = async (e: FormEvent) => {
    e.preventDefault();
    if (!event) return;
    setError(null);

    const isWaitlist = event.availableSeats <= 0;
    const payableAmount = isWaitlist ? 0 : event.price;

    if (payableAmount > 0) {
      if (paymentMethod === 'wallet' && payableAmount > INITIAL_WALLET_BALANCE) {
        setError('Insufficient wallet balance. Choose UPI or Card to complete payment.');
        return;
      }
      if (paymentMethod === 'upi' && !upiId.includes('@')) {
        setError('Please enter a valid UPI ID (e.g., name@bank).');
        return;
      }
      if (paymentMethod === 'card') {
        const digits = cardNumber.replace(/\s+/g, '');
        if (digits.length < 12 || !cardExpiry.trim() || cardCvv.trim().length < 3) {
          setError('Please enter valid card details.');
          return;
        }
      }
    }

    setSubmitting(true);
    try {
      const booking = await bookingsApi.createBooking(event.id);
      setConfirmedBooking(booking);
    } catch (err) {
      setError(extractApiError(err, 'Payment or booking could not be completed.'));
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) {
    return (
      <DashboardLayout>
        <LoadingSpinner label="Preparing your order summary..." />
      </DashboardLayout>
    );
  }

  if (!event) {
    return (
      <DashboardLayout>
        <div className="space-y-4">
          {error && <AlertBanner variant="error" message={error} />}
          <Link to="/events" className="inline-flex items-center gap-1.5 text-sm font-semibold text-indigo-600">
            <ArrowLeft className="w-4 h-4" />
            Back to Events
          </Link>
        </div>
      </DashboardLayout>
    );
  }

  const isWaitlist = event.availableSeats <= 0;
  const amountDue = isWaitlist ? 0 : event.price;
  const remainingWallet = Math.max(0, INITIAL_WALLET_BALANCE - amountDue);

  if (confirmedBooking) {
    const wasPromotedOrConfirmed = confirmedBooking.status === BookingStatus.Confirmed;
    return (
      <DashboardLayout>
        <div className="max-w-2xl mx-auto bg-white rounded-2xl border border-slate-200 shadow-sm p-8 space-y-6">
          <div className="flex flex-col items-center text-center space-y-3">
            <div className="w-14 h-14 rounded-full bg-emerald-50 text-emerald-600 flex items-center justify-center">
              <CheckCircle2 className="w-8 h-8" />
            </div>
            <h1 className="text-2xl font-bold text-slate-900">
              {wasPromotedOrConfirmed ? 'Payment Successful & Seat Confirmed!' : 'Added to Event Waitlist'}
            </h1>
            <p className="text-sm text-slate-500">
              {wasPromotedOrConfirmed
                ? `${formatPrice(amountDue)} has been deducted and your ticket is confirmed.`
                : 'No payment was deducted while you are on the waitlist.'}
            </p>
          </div>

          <div className="rounded-xl bg-slate-50 border border-slate-200 p-5 space-y-3 text-sm">
            <div className="flex justify-between">
              <span className="text-slate-500">Event</span>
              <span className="font-semibold text-slate-900">{event.title}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-slate-500">Booking Reference</span>
              <span className="font-mono font-bold text-indigo-700">{confirmedBooking.bookingReference}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-slate-500">Status</span>
              <BookingStatusBadge
                status={confirmedBooking.status}
                waitlistPosition={confirmedBooking.waitlistPosition}
              />
            </div>
            {wasPromotedOrConfirmed && (
              <>
                <div className="flex justify-between">
                  <span className="text-slate-500">Transaction ID</span>
                  <span className="font-mono text-slate-700">{txnId}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-slate-500">Amount Deducted</span>
                  <span className="font-bold text-emerald-700">{formatPrice(amountDue)}</span>
                </div>
                {paymentMethod === 'wallet' && (
                  <div className="flex justify-between border-t border-slate-200 pt-2">
                    <span className="text-slate-500">Remaining Wallet Balance</span>
                    <span className="font-semibold text-slate-900">{formatPrice(remainingWallet)}</span>
                  </div>
                )}
              </>
            )}
          </div>

          <div className="flex flex-wrap gap-3 justify-center pt-2">
            <button
              type="button"
              onClick={() => navigate('/my-bookings')}
              className="px-5 py-2.5 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700 cursor-pointer"
            >
              View My Bookings
            </button>
            <Link
              to={`/events/${event.id}`}
              className="px-5 py-2.5 rounded-xl border border-slate-300 text-sm font-semibold text-slate-700 hover:bg-slate-50"
            >
              Back to Event
            </Link>
          </div>
        </div>
      </DashboardLayout>
    );
  }

  return (
    <DashboardLayout>
      <div className="max-w-5xl mx-auto space-y-6">
        <Link
          to={`/events/${event.id}`}
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-indigo-600"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Event Details
        </Link>

        <div>
          <h1 className="text-2xl font-bold text-slate-900">Order Summary &amp; Checkout</h1>
          <p className="text-sm text-slate-500">
            Review your event ticket details and complete payment to confirm your seat.
          </p>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}

        {existingBooking ? (
          <div className="bg-white rounded-2xl border border-slate-200 p-6 space-y-4">
            <AlertBanner
              variant="info"
              message={`You already hold an active booking (${existingBooking.bookingReference}) for this event.`}
            />
            <Link
              to="/my-bookings"
              className="inline-block px-4 py-2 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700"
            >
              Go to My Bookings
            </Link>
          </div>
        ) : (
          <div className="grid lg:grid-cols-5 gap-6">
            {/* Payment Form */}
            <form
              onSubmit={handlePayAndBook}
              className="lg:col-span-3 bg-white rounded-2xl border border-slate-200 p-6 space-y-5"
            >
              <div className="flex items-center justify-between border-b border-slate-100 pb-4">
                <h2 className="text-base font-bold text-slate-900">Select Payment Method</h2>
                <span className="inline-flex items-center gap-1 text-xs font-medium text-emerald-700">
                  <Lock className="w-3.5 h-3.5" />
                  Secure Checkout
                </span>
              </div>

              <div className="grid sm:grid-cols-3 gap-3">
                {[
                  { id: 'wallet' as const, label: 'XYZ Wallet', icon: <Wallet className="w-4 h-4" /> },
                  { id: 'upi' as const, label: 'UPI', icon: <Smartphone className="w-4 h-4" /> },
                  { id: 'card' as const, label: 'Card', icon: <CreditCard className="w-4 h-4" /> },
                ].map((m) => (
                  <button
                    key={m.id}
                    type="button"
                    onClick={() => setPaymentMethod(m.id)}
                    className={`flex items-center justify-center gap-2 px-3 py-3 rounded-xl border text-sm font-semibold cursor-pointer transition-colors ${
                      paymentMethod === m.id
                        ? 'border-indigo-600 bg-indigo-50 text-indigo-700'
                        : 'border-slate-200 text-slate-600 hover:bg-slate-50'
                    }`}
                  >
                    {m.icon}
                    {m.label}
                  </button>
                ))}
              </div>

              {paymentMethod === 'wallet' && (
                <div className="rounded-xl bg-slate-50 border border-slate-200 p-4 space-y-2 text-sm">
                  <div className="flex justify-between">
                    <span className="text-slate-600">Current XYZ Wallet Balance</span>
                    <span className="font-bold text-slate-900">{formatPrice(INITIAL_WALLET_BALANCE)}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-slate-600">Amount to Deduct</span>
                    <span className="font-semibold text-rose-700">- {formatPrice(amountDue)}</span>
                  </div>
                  <div className="flex justify-between border-t border-slate-200 pt-2">
                    <span className="font-semibold text-slate-800">Balance After Payment</span>
                    <span className="font-bold text-emerald-700">{formatPrice(remainingWallet)}</span>
                  </div>
                </div>
              )}

              {paymentMethod === 'upi' && (
                <div>
                  <label className="block text-sm font-medium text-slate-700 mb-1">UPI ID *</label>
                  <input
                    type="text"
                    required
                    value={upiId}
                    onChange={(e) => setUpiId(e.target.value)}
                    placeholder="yourname@okaxis"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm"
                  />
                </div>
              )}

              {paymentMethod === 'card' && (
                <div className="grid sm:grid-cols-2 gap-4">
                  <div className="sm:col-span-2">
                    <label className="block text-sm font-medium text-slate-700 mb-1">Card Number *</label>
                    <input
                      type="text"
                      required
                      value={cardNumber}
                      onChange={(e) => setCardNumber(e.target.value)}
                      className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm font-mono"
                    />
                  </div>
                  <div>
                    <label className="block text-sm font-medium text-slate-700 mb-1">Expiry *</label>
                    <input
                      type="text"
                      required
                      value={cardExpiry}
                      onChange={(e) => setCardExpiry(e.target.value)}
                      placeholder="MM/YY"
                      className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-sm font-medium text-slate-700 mb-1">CVV *</label>
                    <input
                      type="password"
                      required
                      maxLength={4}
                      value={cardCvv}
                      onChange={(e) => setCardCvv(e.target.value)}
                      className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm"
                    />
                  </div>
                </div>
              )}

              <button
                type="submit"
                disabled={submitting || !event.isRegistrationOpen}
                className="w-full py-3 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
              >
                {submitting
                  ? 'Processing Payment & Seat...'
                  : isWaitlist
                  ? 'Join Waitlist (No Charge Now)'
                  : `Pay ${formatPrice(amountDue)} & Confirm Seat`}
              </button>
            </form>

            {/* Order Summary Sidebar */}
            <div className="lg:col-span-2 bg-white rounded-2xl border border-slate-200 p-6 space-y-4 h-fit">
              <h2 className="text-base font-bold text-slate-900 border-b border-slate-100 pb-3">
                Order Summary
              </h2>
              <div className="space-y-2">
                <span className="text-xs font-semibold text-indigo-700 bg-indigo-50 px-2.5 py-0.5 rounded-full">
                  {event.categoryName}
                </span>
                <h3 className="text-base font-bold text-slate-900">{event.title}</h3>
                <div className="text-xs text-slate-600 space-y-1.5 pt-1">
                  <p className="flex items-center gap-2">
                    <Calendar className="w-3.5 h-3.5 text-slate-400" />
                    {formatDate(event.eventDate)} • {formatTimeSpan(event.startTime)}
                  </p>
                  <p className="flex items-center gap-2">
                    <MapPin className="w-3.5 h-3.5 text-slate-400" />
                    {event.venue}
                  </p>
                </div>
              </div>

              <div className="border-t border-slate-200 pt-4 space-y-2 text-sm">
                <div className="flex justify-between text-slate-600">
                  <span>1 × Event Seat</span>
                  <span>{formatPrice(event.price)}</span>
                </div>
                <div className="flex justify-between text-slate-600">
                  <span>Platform Fee</span>
                  <span>₹0</span>
                </div>
                {isWaitlist && (
                  <p className="text-xs text-amber-700 bg-amber-50 border border-amber-200 rounded-lg p-2">
                    Event is currently full. You will join the waitlist with ₹0 charged now.
                  </p>
                )}
                <div className="flex justify-between text-base font-bold text-slate-900 border-t border-slate-200 pt-3">
                  <span>Total Payable</span>
                  <span className="text-indigo-700">{formatPrice(amountDue)}</span>
                </div>
              </div>
            </div>
          </div>
        )}
      </div>
    </DashboardLayout>
  );
}
