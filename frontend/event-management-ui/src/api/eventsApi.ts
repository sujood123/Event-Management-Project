import apiClient from './client';
import type {
  EventCategory,
  EventItem,
  EventStatus,
  EventWritePayload,
  PagedResult,
} from '../types';

export interface EventQueryParams {
  search?: string;
  categoryId?: string;
  status?: EventStatus | '';
  timeframe?: 'upcoming' | 'completed' | 'all';
  myEventsOnly?: boolean;
  hasAvailableSeats?: boolean;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
  pageNumber?: number;
  pageSize?: number;
}

export const eventsApi = {
  getEvents: (params: EventQueryParams = {}) => {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, v]) => v !== '' && v !== undefined && v !== null)
    );
    return apiClient
      .get<PagedResult<EventItem>>('/events', { params: cleanParams })
      .then((r) => r.data);
  },

  getEventById: (id: string) =>
    apiClient.get<EventItem>(`/events/${id}`).then((r) => r.data),

  createEvent: (payload: EventWritePayload) =>
    apiClient.post<EventItem>('/events', payload).then((r) => r.data),

  updateEvent: (id: string, payload: EventWritePayload) =>
    apiClient.put<EventItem>(`/events/${id}`, payload).then((r) => r.data),

  deleteEvent: (id: string) => apiClient.delete(`/events/${id}`),

  publishEvent: (id: string) =>
    apiClient.post<EventItem>(`/events/${id}/publish`).then((r) => r.data),

  unpublishEvent: (id: string) =>
    apiClient.post<EventItem>(`/events/${id}/unpublish`).then((r) => r.data),

  cancelEvent: (id: string, reason?: string) =>
    apiClient.post<EventItem>(`/events/${id}/cancel`, { reason }).then((r) => r.data),

  completeEvent: (id: string) =>
    apiClient.post<EventItem>(`/events/${id}/complete`).then((r) => r.data),

  getCategories: (includeInactive = false) =>
    apiClient
      .get<EventCategory[]>('/categories', { params: { includeInactive } })
      .then((r) => r.data),

  createCategory: (payload: { name: string; description?: string }) =>
    apiClient.post<EventCategory>('/categories', payload).then((r) => r.data),

  updateCategory: (id: string, payload: { name: string; description?: string; isActive: boolean }) =>
    apiClient.put<EventCategory>(`/categories/${id}`, payload).then((r) => r.data),

  deleteCategory: (id: string) => apiClient.delete(`/categories/${id}`),
};
