import apiClient from './client';
import type { NotificationItem, PagedResult } from '../types';

export const notificationsApi = {
  getMyNotifications: (params: { unreadOnly?: boolean; pageNumber?: number; pageSize?: number } = {}) =>
    apiClient
      .get<PagedResult<NotificationItem>>('/notifications', { params })
      .then((r) => r.data),

  getUnreadCount: () =>
    apiClient.get<{ unreadCount: number }>('/notifications/unread-count').then((r) => r.data.unreadCount),

  markAsRead: (id: string) =>
    apiClient.patch<NotificationItem>(`/notifications/${id}/read`).then((r) => r.data),

  markAllAsRead: () =>
    apiClient.post<{ markedAsRead: number }>('/notifications/read-all').then((r) => r.data),

  sendEventReminders: (eventId: string) =>
    apiClient
      .post<{ eventId: string; notificationsSent: number }>(`/events/${eventId}/reminders`)
      .then((r) => r.data),
};
