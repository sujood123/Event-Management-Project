import { useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Calendar, MapPin, Search, Users } from 'lucide-react';
import { extractApiError } from '../api/client';
import { eventsApi } from '../api/eventsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { PublicNavbar } from '../components/layout/PublicNavbar';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { Pagination } from '../components/ui/Pagination';
import { EventStatusBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';
import type { EventCategory, EventItem, PagedResult } from '../types';
import { formatDate, formatPrice, formatTimeSpan } from '../utils/formatters';

export function EventsPage() {
  const { isAuthenticated } = useAuth();
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [data, setData] = useState<PagedResult<EventItem> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [search, setSearch] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [timeframe, setTimeframe] = useState<'upcoming' | 'completed' | 'all'>('upcoming');
  const [sortBy, setSortBy] = useState('date');
  const [sortDirection, setSortDirection] = useState<'asc' | 'desc'>('asc');
  const [onlyAvailable, setOnlyAvailable] = useState(false);
  const [pageNumber, setPageNumber] = useState(1);

  useEffect(() => {
    eventsApi.getCategories().then(setCategories).catch(() => {});
  }, []);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError(null);

    eventsApi
      .getEvents({
        search: search.trim() || undefined,
        categoryId: categoryId || undefined,
        timeframe,
        sortBy,
        sortDirection,
        hasAvailableSeats: onlyAvailable ? true : undefined,
        pageNumber,
        pageSize: 9,
      })
      .then((res) => {
        if (active) setData(res);
      })
      .catch((err) => {
        if (active) setError(extractApiError(err, 'Failed to load events.'));
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [search, categoryId, timeframe, sortBy, sortDirection, onlyAvailable, pageNumber]);

  const wrapper = (content: ReactNode) =>
    isAuthenticated ? (
      <DashboardLayout>{content}</DashboardLayout>
    ) : (
      <div className="min-h-screen bg-slate-50 flex flex-col">
        <PublicNavbar />
        <main className="max-w-7xl w-full mx-auto px-4 sm:px-6 lg:px-8 py-8 flex-1">{content}</main>
      </div>
    );

  return wrapper(
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Browse Events</h1>
          <p className="text-sm text-slate-500">
            Search, filter, and register for upcoming EMS Pvt. Ltd. programmes.
          </p>
        </div>
      </div>

      {/* Filters Bar */}
      <div className="bg-white rounded-2xl border border-slate-200 p-4 grid sm:grid-cols-2 lg:grid-cols-5 gap-3">
        <div className="relative lg:col-span-2">
          <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
          <input
            type="text"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPageNumber(1);
            }}
            placeholder="Search by title, description, or venue..."
            className="w-full rounded-xl border border-slate-300 pl-9 pr-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
          />
        </div>

        <select
          value={categoryId}
          onChange={(e) => {
            setCategoryId(e.target.value);
            setPageNumber(1);
          }}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
        >
          <option value="">All Categories</option>
          {categories.map((cat) => (
            <option key={cat.id} value={cat.id}>
              {cat.name}
            </option>
          ))}
        </select>

        <select
          value={timeframe}
          onChange={(e) => {
            setTimeframe(e.target.value as 'upcoming' | 'completed' | 'all');
            setPageNumber(1);
          }}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
        >
          <option value="upcoming">Upcoming</option>
          <option value="completed">Completed</option>
          <option value="all">All Timeframes</option>
        </select>

        <div className="flex gap-2">
          <select
            value={`${sortBy}:${sortDirection}`}
            onChange={(e) => {
              const [s, d] = e.target.value.split(':');
              setSortBy(s);
              setSortDirection(d as 'asc' | 'desc');
              setPageNumber(1);
            }}
            className="flex-1 rounded-xl border border-slate-300 px-3 py-2 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
          >
            <option value="date:asc">Date (Soonest)</option>
            <option value="date:desc">Date (Latest)</option>
            <option value="title:asc">Title (A–Z)</option>
            <option value="registrations:desc">Most Popular</option>
          </select>
        </div>

        <label className="sm:col-span-2 lg:col-span-5 flex items-center gap-2 text-xs font-medium text-slate-600 cursor-pointer pt-1">
          <input
            type="checkbox"
            checked={onlyAvailable}
            onChange={(e) => {
              setOnlyAvailable(e.target.checked);
              setPageNumber(1);
            }}
            className="rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
          />
          Show only events with available seats
        </label>
      </div>

      {error && <AlertBanner variant="error" message={error} />}

      {loading ? (
        <LoadingSpinner label="Loading events..." />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          title="No matching events found"
          description="Try clearing your search or adjusting the category and timeframe filters."
        />
      ) : (
        <>
          <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
            {data.items.map((ev) => (
              <div
                key={ev.id}
                className="bg-white rounded-2xl border border-slate-200 p-5 shadow-xs flex flex-col justify-between gap-4 hover:border-indigo-200 transition-colors"
              >
                <div className="space-y-3">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-xs font-semibold text-indigo-600 bg-indigo-50 px-2.5 py-0.5 rounded-full">
                      {ev.categoryName}
                    </span>
                    <div className="flex items-center gap-1.5">
                      <span className="text-xs font-bold text-emerald-700 bg-emerald-50 border border-emerald-200 px-2.5 py-0.5 rounded-full">
                        {formatPrice(ev.price)}
                      </span>
                      <EventStatusBadge status={ev.status} />
                    </div>
                  </div>
                  <h2 className="text-lg font-bold text-slate-900 line-clamp-2">{ev.title}</h2>
                  <p className="text-sm text-slate-500 line-clamp-2">{ev.description}</p>
                </div>

                <div className="space-y-2.5 pt-3 border-t border-slate-100 text-xs text-slate-600">
                  <div className="flex items-center gap-2">
                    <Calendar className="w-4 h-4 text-slate-400 shrink-0" />
                    <span>
                      {formatDate(ev.eventDate)} • {formatTimeSpan(ev.startTime)} –{' '}
                      {formatTimeSpan(ev.endTime)}
                    </span>
                  </div>
                  <div className="flex items-center gap-2">
                    <MapPin className="w-4 h-4 text-slate-400 shrink-0" />
                    <span className="truncate">{ev.venue}</span>
                  </div>
                  <div className="flex items-center gap-2">
                    <Users className="w-4 h-4 text-slate-400 shrink-0" />
                    <span>
                      {ev.currentRegistrationCount}/{ev.maxCapacity} registered
                      {ev.waitlistCount > 0 ? ` • ${ev.waitlistCount} waitlisted` : ''}
                    </span>
                  </div>

                  <Link
                    to={`/events/${ev.id}`}
                    className="mt-2 block w-full text-center py-2 rounded-xl bg-indigo-50 text-indigo-700 font-semibold hover:bg-indigo-100 transition-colors"
                  >
                    View Event Details
                  </Link>
                </div>
              </div>
            ))}
          </div>

          <Pagination
            pageNumber={data.pageNumber}
            totalPages={data.totalPages}
            totalCount={data.totalCount}
            onPageChange={setPageNumber}
          />
        </>
      )}
    </div>
  );
}
