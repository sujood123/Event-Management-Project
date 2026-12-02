import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { extractApiError } from '../api/client';
import { eventsApi } from '../api/eventsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, LoadingSpinner } from '../components/ui/Feedback';
import type { EventCategory } from '../types';
import { toDateInputValue, toDateTimeLocalValue } from '../utils/formatters';

export function EventFormPage() {
  const { id } = useParams<{ id: string }>();
  const isEdit = Boolean(id);
  const navigate = useNavigate();

  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [form, setForm] = useState({
    title: '',
    description: '',
    categoryId: '',
    eventDate: '',
    startTime: '09:30',
    endTime: '17:00',
    venue: '',
    imageUrl: '',
    maxCapacity: 50,
    price: 4500,
    registrationDeadline: '',
    publishImmediately: true,
  });

  useEffect(() => {
    const load = async () => {
      try {
        const cats = await eventsApi.getCategories(false);
        setCategories(cats);

        if (isEdit && id) {
          const ev = await eventsApi.getEventById(id);
          setForm({
            title: ev.title,
            description: ev.description,
            categoryId: ev.categoryId,
            eventDate: toDateInputValue(ev.eventDate),
            startTime: ev.startTime.slice(0, 5),
            endTime: ev.endTime.slice(0, 5),
            venue: ev.venue,
            imageUrl: ev.imageUrl ?? '',
            maxCapacity: ev.maxCapacity,
            price: ev.price ?? 0,
            registrationDeadline: toDateTimeLocalValue(ev.registrationDeadline),
            publishImmediately: false,
          });
        } else if (cats.length > 0) {
          setForm((prev) => ({ ...prev, categoryId: cats[0].id }));
        }
      } catch (err) {
        setError(extractApiError(err, 'Failed to load form data.'));
      } finally {
        setLoading(false);
      }
    };
    load();
  }, [id, isEdit]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);

    if (form.endTime <= form.startTime) {
      setError('End time must be later than start time.');
      return;
    }

    const payload = {
      title: form.title.trim(),
      description: form.description.trim(),
      categoryId: form.categoryId,
      eventDate: `${form.eventDate}T00:00:00Z`,
      startTime: `${form.startTime}:00`,
      endTime: `${form.endTime}:00`,
      venue: form.venue.trim(),
      imageUrl: form.imageUrl.trim() || undefined,
      maxCapacity: Number(form.maxCapacity),
      price: Number(form.price),
      registrationDeadline: new Date(form.registrationDeadline).toISOString(),
      publishImmediately: !isEdit ? form.publishImmediately : undefined,
    };

    setSubmitting(true);
    try {
      if (isEdit && id) {
        await eventsApi.updateEvent(id, payload);
      } else {
        await eventsApi.createEvent(payload);
      }
      navigate('/manage/events');
    } catch (err) {
      setError(extractApiError(err, 'Unable to save event.'));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <DashboardLayout>
      <div className="max-w-3xl mx-auto space-y-6">
        <div className="flex items-center justify-between">
          <div>
            <Link
              to="/manage/events"
              className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-indigo-600 mb-2"
            >
              <ArrowLeft className="w-4 h-4" />
              Back to Manage Events
            </Link>
            <h1 className="text-2xl font-bold text-slate-900">
              {isEdit ? 'Edit Event' : 'Create New Event'}
            </h1>
          </div>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}

        {loading ? (
          <LoadingSpinner label="Loading event form..." />
        ) : (
          <form
            onSubmit={handleSubmit}
            className="bg-white rounded-2xl border border-slate-200 p-6 sm:p-8 space-y-5"
          >
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Event Title *</label>
              <input
                type="text"
                required
                maxLength={200}
                value={form.title}
                onChange={(e) => setForm({ ...form, title: e.target.value })}
                placeholder="e.g., .NET 8 Clean Architecture Summit"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Description *</label>
              <textarea
                rows={4}
                required
                maxLength={4000}
                value={form.description}
                onChange={(e) => setForm({ ...form, description: e.target.value })}
                placeholder="Agenda, speakers, prerequisites..."
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>

            <div className="grid sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">Category *</label>
                <select
                  required
                  value={form.categoryId}
                  onChange={(e) => setForm({ ...form, categoryId: e.target.value })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
                >
                  {categories.map((cat) => (
                    <option key={cat.id} value={cat.id}>
                      {cat.name}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Maximum Capacity *
                </label>
                <input
                  type="number"
                  required
                  min={1}
                  max={50000}
                  value={form.maxCapacity}
                  onChange={(e) => setForm({ ...form, maxCapacity: Number(e.target.value) })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Ticket Price (₹, 0 for Free) *
                </label>
                <input
                  type="number"
                  required
                  min={0}
                  max={1000000}
                  step="0.01"
                  value={form.price}
                  onChange={(e) => setForm({ ...form, price: Number(e.target.value) })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">Event Date *</label>
                <input
                  type="date"
                  required
                  value={form.eventDate}
                  onChange={(e) => setForm({ ...form, eventDate: e.target.value })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Registration Deadline *
                </label>
                <input
                  type="datetime-local"
                  required
                  value={form.registrationDeadline}
                  onChange={(e) => setForm({ ...form, registrationDeadline: e.target.value })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">Start Time *</label>
                <input
                  type="time"
                  required
                  value={form.startTime}
                  onChange={(e) => setForm({ ...form, startTime: e.target.value })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">End Time *</label>
                <input
                  type="time"
                  required
                  value={form.endTime}
                  onChange={(e) => setForm({ ...form, endTime: e.target.value })}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Venue *</label>
              <input
                type="text"
                required
                maxLength={300}
                value={form.venue}
                onChange={(e) => setForm({ ...form, venue: e.target.value })}
                placeholder="XYZ Auditorium / MS Teams Live Link"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Banner Image URL (optional)
              </label>
              <input
                type="url"
                maxLength={500}
                value={form.imageUrl}
                onChange={(e) => setForm({ ...form, imageUrl: e.target.value })}
                placeholder="https://example.com/banner.jpg"
                className="w-full rounded-xl border border-slate-300 px-3.5 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>

            {!isEdit && (
              <label className="flex items-center gap-2 text-sm text-slate-700 cursor-pointer">
                <input
                  type="checkbox"
                  checked={form.publishImmediately}
                  onChange={(e) => setForm({ ...form, publishImmediately: e.target.checked })}
                  className="rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
                />
                Publish immediately (uncheck to save as Draft)
              </label>
            )}

            <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
              <Link
                to="/manage/events"
                className="px-4 py-2.5 rounded-xl border border-slate-300 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                Cancel
              </Link>
              <button
                type="submit"
                disabled={submitting}
                className="px-5 py-2.5 rounded-xl bg-indigo-600 text-white text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
              >
                {submitting ? 'Saving...' : isEdit ? 'Update Event' : 'Create Event'}
              </button>
            </div>
          </form>
        )}
      </div>
    </DashboardLayout>
  );
}
