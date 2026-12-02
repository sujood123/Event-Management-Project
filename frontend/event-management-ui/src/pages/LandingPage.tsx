import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Calendar, CheckCircle2, Clock, MapPin, ShieldCheck, Sparkles, Users } from 'lucide-react';
import { eventsApi } from '../api/eventsApi';
import { PublicNavbar } from '../components/layout/PublicNavbar';
import { EventStatusBadge } from '../components/ui/StatusBadge';
import type { EventItem } from '../types';
import { formatDate, formatPrice, formatTimeSpan } from '../utils/formatters';

export function LandingPage() {
  const [featuredEvents, setFeaturedEvents] = useState<EventItem[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    eventsApi
      .getEvents({ timeframe: 'upcoming', pageSize: 3, pageNumber: 1 })
      .then((res) => setFeaturedEvents(res.items))
      .catch(() => setFeaturedEvents([]))
      .finally(() => setLoading(false));
  }, []);

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col">
      <PublicNavbar />

      {/* Hero */}
      <section className="bg-gradient-to-br from-indigo-950 via-indigo-900 to-slate-900 text-white py-20 px-4 sm:px-6 lg:px-8">
        <div className="max-w-7xl mx-auto grid lg:grid-cols-2 gap-12 items-center">
          <div className="space-y-6">
            <span className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-indigo-500/20 border border-indigo-400/30 text-indigo-200 text-xs font-semibold">
              <Sparkles className="w-3.5 h-3.5" />
              XYZ Events Pvt. Ltd. — Official Event Portal
            </span>
            <h1 className="text-4xl sm:text-5xl font-extrabold tracking-tight leading-tight">
              Centralised Event &amp; Seat Management, Zero Spreadsheets.
            </h1>
            <p className="text-base sm:text-lg text-indigo-100/90 max-w-xl">
              Discover technical conferences, workshops, hackathons, webinars, and cultural
              gatherings across XYZ Events—complete with instant registration, duplicate prevention,
              and automatic FIFO waitlist promotion.
            </p>
            <div className="flex flex-wrap gap-3 pt-2">
              <Link
                to="/events"
                className="inline-flex items-center gap-2 px-6 py-3 rounded-xl bg-white text-indigo-950 font-semibold text-sm hover:bg-indigo-50 transition-colors"
              >
                Explore Events
                <ArrowRight className="w-4 h-4" />
              </Link>
              <Link
                to="/register"
                className="inline-flex items-center gap-2 px-6 py-3 rounded-xl bg-indigo-600 border border-indigo-400/40 text-white font-semibold text-sm hover:bg-indigo-500 transition-colors"
              >
                Create Participant Account
              </Link>
            </div>
          </div>

          <div className="grid sm:grid-cols-2 gap-4">
            {[
              {
                icon: <ShieldCheck className="w-5 h-5 text-emerald-400" />,
                title: 'Role-Based Access',
                desc: 'Dedicated dashboards and permissions for Participants, Organisers, and Super Admins.',
              },
              {
                icon: <Users className="w-5 h-5 text-sky-400" />,
                title: 'Zero Overbooking',
                desc: 'Transactional capacity checks guarantee simultaneous bookings never exceed venue limits.',
              },
              {
                icon: <Clock className="w-5 h-5 text-amber-400" />,
                title: 'Automatic Waitlist',
                desc: 'When a seat opens from a cancellation, the next participant in queue is promoted instantly.',
              },
              {
                icon: <CheckCircle2 className="w-5 h-5 text-purple-400" />,
                title: 'Live Analytics & Reports',
                desc: 'Track attendance, capacity utilisation, and event-wise booking metrics in real time.',
              },
            ].map((item) => (
              <div
                key={item.title}
                className="rounded-2xl bg-white/10 backdrop-blur border border-white/15 p-5 space-y-2"
              >
                <div className="p-2 w-fit rounded-lg bg-white/10">{item.icon}</div>
                <h3 className="font-semibold text-white text-sm">{item.title}</h3>
                <p className="text-xs text-indigo-100/80 leading-relaxed">{item.desc}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Featured Upcoming Events */}
      <section className="max-w-7xl w-full mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-8 flex-1">
        <div className="flex items-center justify-between gap-4">
          <div>
            <h2 className="text-2xl font-bold text-slate-900">Upcoming Events</h2>
            <p className="text-sm text-slate-500 mt-1">
              Browse published conferences, workshops, and hackathons open for registration.
            </p>
          </div>
          <Link
            to="/events"
            className="inline-flex items-center gap-1.5 text-sm font-semibold text-indigo-600 hover:text-indigo-700"
          >
            View All Events
            <ArrowRight className="w-4 h-4" />
          </Link>
        </div>

        {loading ? (
          <div className="grid md:grid-cols-3 gap-6">
            {[1, 2, 3].map((n) => (
              <div key={n} className="h-64 rounded-2xl bg-white border border-slate-200 animate-pulse" />
            ))}
          </div>
        ) : featuredEvents.length === 0 ? (
          <div className="rounded-2xl bg-white border border-slate-200 p-8 text-center text-sm text-slate-500">
            No upcoming published events yet. Sign in as an Event Organiser to publish the first event!
          </div>
        ) : (
          <div className="grid md:grid-cols-3 gap-6">
            {featuredEvents.map((ev) => (
              <Link
                key={ev.id}
                to={`/events/${ev.id}`}
                className="group bg-white rounded-2xl border border-slate-200 p-6 shadow-xs hover:shadow-md hover:border-indigo-200 transition-all flex flex-col justify-between gap-4"
              >
                <div className="space-y-3">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-xs font-semibold text-indigo-600 bg-indigo-50 px-2.5 py-1 rounded-full">
                      {ev.categoryName}
                    </span>
                    <EventStatusBadge status={ev.status} />
                  </div>
                  <h3 className="text-lg font-bold text-slate-900 group-hover:text-indigo-600 line-clamp-2">
                    {ev.title}
                  </h3>
                  <p className="text-sm text-slate-500 line-clamp-2">{ev.description}</p>
                </div>

                <div className="space-y-2 pt-3 border-t border-slate-100 text-xs text-slate-600">
                  <div className="flex items-center gap-2">
                    <Calendar className="w-4 h-4 text-slate-400" />
                    <span>
                      {formatDate(ev.eventDate)} • {formatTimeSpan(ev.startTime)}
                    </span>
                  </div>
                  <div className="flex items-center gap-2">
                    <MapPin className="w-4 h-4 text-slate-400" />
                    <span className="truncate">{ev.venue}</span>
                  </div>
                  <div className="flex items-center justify-between pt-1 font-medium">
                    <span className="text-slate-500">
                      {formatPrice(ev.price)} •{' '}
                      {ev.availableSeats > 0
                        ? `${ev.availableSeats} seats left`
                        : `Waitlist open (${ev.waitlistCount})`}
                    </span>
                    <span className="text-indigo-600 group-hover:underline">Details →</span>
                  </div>
                </div>
              </Link>
            ))}
          </div>
        )}
      </section>

      <footer className="border-t border-slate-200 bg-white py-6 px-4 text-center text-xs text-slate-500">
        © 2026 XYZ Events Pvt. Ltd. • Built with ASP.NET Core 8, SQL Server &amp; React TypeScript
      </footer>
    </div>
  );
}
