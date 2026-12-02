import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { CalendarPlus, Plus, Trash2 } from 'lucide-react';
import { extractApiError } from '../api/client';
import { eventsApi } from '../api/eventsApi';
import { notificationsApi } from '../api/notificationsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { Pagination } from '../components/ui/Pagination';
import { EventStatusBadge } from '../components/ui/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { EventStatus, type EventCategory, type EventItem, type PagedResult } from '../types';
import { formatDate, formatPrice } from '../utils/formatters';

export function ManageEventsPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('SuperAdmin');

  const [tab, setTab] = useState<'events' | 'categories'>('events');
  const [eventsData, setEventsData] = useState<PagedResult<EventItem> | null>(null);
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [loading, setLoading] = useState(true);
  const [pageNumber, setPageNumber] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [confirmState, setConfirmState] = useState<{
    open: boolean;
    type: 'cancel' | 'delete';
    event: EventItem | null;
  }>({ open: false, type: 'cancel', event: null });
  const [busyAction, setBusyAction] = useState(false);

  // Category creation state
  const [catName, setCatName] = useState('');
  const [catDesc, setCatDesc] = useState('');

  const loadEvents = useCallback(async () => {
    setLoading(true);
    try {
      const res = await eventsApi.getEvents({
        myEventsOnly: !isAdmin,
        timeframe: 'all',
        sortBy: 'createdAt',
        sortDirection: 'desc',
        pageNumber,
        pageSize: 10,
      });
      setEventsData(res);
    } catch (err) {
      setError(extractApiError(err, 'Failed to load events.'));
    } finally {
      setLoading(false);
    }
  }, [isAdmin, pageNumber]);

  const loadCategories = useCallback(async () => {
    try {
      const cats = await eventsApi.getCategories(true);
      setCategories(cats);
    } catch (err) {
      setError(extractApiError(err, 'Failed to load categories.'));
    }
  }, []);

  useEffect(() => {
    loadEvents();
    loadCategories();
  }, [loadEvents, loadCategories]);

  const runLifecycleAction = async (
    action: () => Promise<unknown>,
    successMsg: string
  ) => {
    setError(null);
    setSuccess(null);
    try {
      await action();
      setSuccess(successMsg);
      await loadEvents();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleConfirmDialog = async (reason?: string) => {
    if (!confirmState.event) return;
    setBusyAction(true);
    setError(null);
    try {
      if (confirmState.type === 'cancel') {
        await eventsApi.cancelEvent(confirmState.event.id, reason);
        setSuccess(`Event '${confirmState.event.title}' cancelled and attendees notified.`);
      } else {
        await eventsApi.deleteEvent(confirmState.event.id);
        setSuccess(`Event '${confirmState.event.title}' deleted.`);
      }
      setConfirmState({ open: false, type: 'cancel', event: null });
      await loadEvents();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusyAction(false);
    }
  };

  const handleCreateCategory = async (e: FormEvent) => {
    e.preventDefault();
    if (!catName.trim()) return;
    setError(null);
    setSuccess(null);
    try {
      await eventsApi.createCategory({ name: catName.trim(), description: catDesc.trim() || undefined });
      setCatName('');
      setCatDesc('');
      setSuccess('Category created.');
      await loadCategories();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleToggleCategory = async (cat: EventCategory) => {
    setError(null);
    try {
      await eventsApi.updateCategory(cat.id, {
        name: cat.name,
        description: cat.description ?? undefined,
        isActive: !cat.isActive,
      });
      await loadCategories();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleDeleteCategory = async (cat: EventCategory) => {
    setError(null);
    try {
      await eventsApi.deleteCategory(cat.id);
      setSuccess(`Category '${cat.name}' deleted.`);
      await loadCategories();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-slate-900">Event &amp; Category Management</h1>
            <p className="text-sm text-slate-500">
              Publish, edit, cancel events, and maintain event categories.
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

        <div className="flex gap-2 border-b border-slate-200">
          <button
            type="button"
            onClick={() => setTab('events')}
            className={`px-4 py-2.5 text-sm font-semibold border-b-2 cursor-pointer ${
              tab === 'events'
                ? 'border-indigo-600 text-indigo-600'
                : 'border-transparent text-slate-500 hover:text-slate-800'
            }`}
          >
            Events
          </button>
          <button
            type="button"
            onClick={() => setTab('categories')}
            className={`px-4 py-2.5 text-sm font-semibold border-b-2 cursor-pointer ${
              tab === 'categories'
                ? 'border-indigo-600 text-indigo-600'
                : 'border-transparent text-slate-500 hover:text-slate-800'
            }`}
          >
            Categories ({categories.length})
          </button>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}
        {success && <AlertBanner variant="success" message={success} onDismiss={() => setSuccess(null)} />}

        {tab === 'events' ? (
          loading ? (
            <LoadingSpinner label="Loading events..." />
          ) : !eventsData || eventsData.items.length === 0 ? (
            <EmptyState
              title="No events found"
              description="Create a new event to begin managing schedules and registrations."
            />
          ) : (
            <div className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4">
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                    <tr>
                      <th className="py-3 pr-4">Title</th>
                      <th className="py-3 pr-4">Date</th>
                      <th className="py-3 pr-4">Price</th>
                      <th className="py-3 pr-4">Status</th>
                      <th className="py-3 pr-4">Seats</th>
                      <th className="py-3 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {eventsData.items.map((ev) => (
                      <tr key={ev.id} className="hover:bg-slate-50">
                        <td className="py-3 pr-4">
                          <Link to={`/events/${ev.id}`} className="font-semibold text-slate-900 hover:text-indigo-600">
                            {ev.title}
                          </Link>
                          <p className="text-xs text-slate-500">{ev.categoryName}</p>
                        </td>
                        <td className="py-3 pr-4 text-slate-600">{formatDate(ev.eventDate)}</td>
                        <td className="py-3 pr-4 font-semibold text-slate-700">{formatPrice(ev.price)}</td>
                        <td className="py-3 pr-4">
                          <EventStatusBadge status={ev.status} />
                        </td>
                        <td className="py-3 pr-4 text-slate-700">
                          {ev.currentRegistrationCount}/{ev.maxCapacity}
                          {ev.waitlistCount > 0 && (
                            <span className="text-xs text-amber-600 ml-1">({ev.waitlistCount} WL)</span>
                          )}
                        </td>
                        <td className="py-3 text-right space-x-2 whitespace-nowrap">
                          {ev.status !== EventStatus.Cancelled && ev.status !== EventStatus.Completed && (
                            <Link
                              to={`/events/${ev.id}/edit`}
                              className="px-2.5 py-1 rounded-lg border border-slate-300 text-xs font-medium text-slate-700 hover:bg-slate-100"
                            >
                              Edit
                            </Link>
                          )}
                          {ev.status === EventStatus.Draft && (
                            <button
                              type="button"
                              onClick={() =>
                                runLifecycleAction(() => eventsApi.publishEvent(ev.id), 'Event published.')
                              }
                              className="px-2.5 py-1 rounded-lg bg-emerald-600 text-white text-xs font-medium hover:bg-emerald-700 cursor-pointer"
                            >
                              Publish
                            </button>
                          )}
                          {ev.status === EventStatus.Published && (
                            <>
                              <button
                                type="button"
                                onClick={async () => {
                                  setError(null);
                                  setSuccess(null);
                                  try {
                                    const res = await notificationsApi.sendEventReminders(ev.id);
                                    setSuccess(
                                      `Sent reminder to ${res.notificationsSent} confirmed attendee(s) for '${ev.title}'.`
                                    );
                                  } catch (err) {
                                    setError(extractApiError(err));
                                  }
                                }}
                                className="px-2.5 py-1 rounded-lg bg-sky-50 text-sky-700 border border-sky-200 text-xs font-medium hover:bg-sky-100 cursor-pointer"
                              >
                                Remind
                              </button>
                              <button
                                type="button"
                                onClick={() =>
                                  runLifecycleAction(() => eventsApi.unpublishEvent(ev.id), 'Event reverted to Draft.')
                                }
                                className="px-2.5 py-1 rounded-lg border border-slate-300 text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                              >
                                Unpublish
                              </button>
                              <button
                                type="button"
                                onClick={() =>
                                  runLifecycleAction(() => eventsApi.completeEvent(ev.id), 'Event marked Completed.')
                                }
                                className="px-2.5 py-1 rounded-lg bg-indigo-600 text-white text-xs font-medium hover:bg-indigo-700 cursor-pointer"
                              >
                                Complete
                              </button>
                            </>
                          )}
                          {ev.status !== EventStatus.Cancelled && ev.status !== EventStatus.Completed && (
                            <button
                              type="button"
                              onClick={() => setConfirmState({ open: true, type: 'cancel', event: ev })}
                              className="px-2.5 py-1 rounded-lg bg-amber-50 text-amber-800 border border-amber-200 text-xs font-medium hover:bg-amber-100 cursor-pointer"
                            >
                              Cancel
                            </button>
                          )}
                          <button
                            type="button"
                            onClick={() => setConfirmState({ open: true, type: 'delete', event: ev })}
                            className="px-2.5 py-1 rounded-lg bg-rose-50 text-rose-700 border border-rose-200 text-xs font-medium hover:bg-rose-100 cursor-pointer"
                          >
                            Delete
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <Pagination
                pageNumber={eventsData.pageNumber}
                totalPages={eventsData.totalPages}
                totalCount={eventsData.totalCount}
                onPageChange={setPageNumber}
              />
            </div>
          )
        ) : (
          <div className="grid lg:grid-cols-3 gap-6">
            <form
              onSubmit={handleCreateCategory}
              className="bg-white rounded-2xl border border-slate-200 p-5 space-y-4 h-fit"
            >
              <h2 className="text-base font-bold text-slate-900">Add Category</h2>
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">Name *</label>
                <input
                  type="text"
                  required
                  value={catName}
                  onChange={(e) => setCatName(e.target.value)}
                  placeholder="e.g., Leadership Summit"
                  className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">Description</label>
                <textarea
                  rows={2}
                  value={catDesc}
                  onChange={(e) => setCatDesc(e.target.value)}
                  className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
                />
              </div>
              <button
                type="submit"
                className="w-full inline-flex items-center justify-center gap-1.5 py-2 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700 cursor-pointer"
              >
                <Plus className="w-4 h-4" />
                Add Category
              </button>
            </form>

            <div className="lg:col-span-2 bg-white rounded-2xl border border-slate-200 p-5 overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead className="text-xs uppercase text-slate-500 border-b border-slate-200">
                  <tr>
                    <th className="py-2.5 pr-4">Category</th>
                    <th className="py-2.5 pr-4">Events</th>
                    <th className="py-2.5 pr-4">Status</th>
                    <th className="py-2.5 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {categories.map((cat) => (
                    <tr key={cat.id}>
                      <td className="py-3 pr-4">
                        <p className="font-semibold text-slate-900">{cat.name}</p>
                        {cat.description && <p className="text-xs text-slate-500">{cat.description}</p>}
                      </td>
                      <td className="py-3 pr-4">{cat.eventCount}</td>
                      <td className="py-3 pr-4">
                        <span
                          className={`px-2 py-0.5 rounded-full text-xs font-medium ${
                            cat.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'
                          }`}
                        >
                          {cat.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </td>
                      <td className="py-3 text-right space-x-2">
                        <button
                          type="button"
                          onClick={() => handleToggleCategory(cat)}
                          className="text-xs font-medium text-indigo-600 hover:underline cursor-pointer"
                        >
                          {cat.isActive ? 'Deactivate' : 'Activate'}
                        </button>
                        <button
                          type="button"
                          onClick={() => handleDeleteCategory(cat)}
                          className="inline-flex items-center text-xs font-medium text-rose-600 hover:underline cursor-pointer"
                        >
                          <Trash2 className="w-3.5 h-3.5 mr-0.5" />
                          Delete
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      <ConfirmDialog
        open={confirmState.open}
        title={confirmState.type === 'cancel' ? 'Cancel Event' : 'Delete Event'}
        message={
          confirmState.type === 'cancel'
            ? `Cancelling '${confirmState.event?.title}' will automatically cancel all active and waitlisted bookings and notify participants.`
            : `Are you sure you want to permanently delete '${confirmState.event?.title}'?`
        }
        confirmLabel={confirmState.type === 'cancel' ? 'Cancel Event' : 'Delete Permanently'}
        withReasonInput={confirmState.type === 'cancel'}
        reasonPlaceholder="Optional cancellation reason sent to participants..."
        isSubmitting={busyAction}
        onConfirm={handleConfirmDialog}
        onCancel={() => setConfirmState({ open: false, type: 'cancel', event: null })}
      />
    </DashboardLayout>
  );
}
