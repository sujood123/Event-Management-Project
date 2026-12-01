import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Bell, Check, CheckCheck } from 'lucide-react';
import { extractApiError } from '../api/client';
import { notificationsApi } from '../api/notificationsApi';
import { DashboardLayout } from '../components/layout/DashboardLayout';
import { AlertBanner, EmptyState, LoadingSpinner } from '../components/ui/Feedback';
import { Pagination } from '../components/ui/Pagination';
import type { NotificationItem, PagedResult } from '../types';
import { formatDateTime } from '../utils/formatters';

export function NotificationsPage() {
  const [data, setData] = useState<PagedResult<NotificationItem> | null>(null);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [pageNumber, setPageNumber] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadNotifications = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await notificationsApi.getMyNotifications({
        unreadOnly,
        pageNumber,
        pageSize: 15,
      });
      setData(res);
    } catch (err) {
      setError(extractApiError(err, 'Failed to load notifications.'));
    } finally {
      setLoading(false);
    }
  }, [unreadOnly, pageNumber]);

  useEffect(() => {
    loadNotifications();
  }, [loadNotifications]);

  const handleMarkRead = async (id: string) => {
    setError(null);
    try {
      await notificationsApi.markAsRead(id);
      await loadNotifications();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleMarkAllRead = async () => {
    setError(null);
    setSuccess(null);
    try {
      const res = await notificationsApi.markAllAsRead();
      setSuccess(`Marked ${res.markedAsRead} notification(s) as read.`);
      await loadNotifications();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <DashboardLayout>
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <div className="p-2.5 rounded-xl bg-indigo-50 text-indigo-600">
              <Bell className="w-5 h-5" />
            </div>
            <div>
              <h1 className="text-2xl font-bold text-slate-900">Notifications</h1>
              <p className="text-sm text-slate-500">
                Booking confirmations, waitlist promotions, reminders, and event updates.
              </p>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <label className="flex items-center gap-2 text-sm text-slate-700 cursor-pointer">
              <input
                type="checkbox"
                checked={unreadOnly}
                onChange={(e) => {
                  setUnreadOnly(e.target.checked);
                  setPageNumber(1);
                }}
                className="rounded border-slate-300 text-indigo-600"
              />
              Unread only
            </label>
            <button
              type="button"
              onClick={handleMarkAllRead}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-slate-300 bg-white text-sm font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
            >
              <CheckCheck className="w-4 h-4 text-indigo-600" />
              Mark All Read
            </button>
          </div>
        </div>

        {error && <AlertBanner variant="error" message={error} onDismiss={() => setError(null)} />}
        {success && <AlertBanner variant="success" message={success} onDismiss={() => setSuccess(null)} />}

        {loading ? (
          <LoadingSpinner label="Loading notifications..." />
        ) : !data || data.items.length === 0 ? (
          <EmptyState
            title={unreadOnly ? 'No unread notifications' : 'No notifications yet'}
            description="Notifications appear automatically when you book, cancel, get promoted from a waitlist, or receive event reminders."
          />
        ) : (
          <div className="bg-white rounded-2xl border border-slate-200 divide-y divide-slate-100">
            {data.items.map((n) => (
              <div
                key={n.id}
                className={`p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4 ${
                  n.isRead ? 'bg-white' : 'bg-indigo-50/40'
                }`}
              >
                <div className="space-y-1">
                  <div className="flex items-center gap-2">
                    {!n.isRead && (
                      <span className="w-2 h-2 rounded-full bg-indigo-600 shrink-0" />
                    )}
                    <h2 className="text-sm font-bold text-slate-900">{n.title}</h2>
                    <span className="text-xs px-2 py-0.5 rounded-full bg-slate-100 text-slate-600">
                      {n.typeName}
                    </span>
                  </div>
                  <p className="text-sm text-slate-600">{n.message}</p>
                  <div className="flex items-center gap-3 text-xs text-slate-400 pt-1">
                    <span>{formatDateTime(n.createdAt)}</span>
                    {n.eventId && (
                      <Link
                        to={`/events/${n.eventId}`}
                        className="text-indigo-600 font-medium hover:underline"
                      >
                        View Event →
                      </Link>
                    )}
                  </div>
                </div>

                {!n.isRead && (
                  <button
                    type="button"
                    onClick={() => handleMarkRead(n.id)}
                    className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg border border-indigo-200 text-indigo-700 text-xs font-semibold hover:bg-indigo-50 shrink-0 cursor-pointer"
                  >
                    <Check className="w-3.5 h-3.5" />
                    Mark Read
                  </button>
                )}
              </div>
            ))}

            <div className="px-5 pb-4">
              <Pagination
                pageNumber={data.pageNumber}
                totalPages={data.totalPages}
                totalCount={data.totalCount}
                onPageChange={setPageNumber}
              />
            </div>
          </div>
        )}
      </div>
    </DashboardLayout>
  );
}
