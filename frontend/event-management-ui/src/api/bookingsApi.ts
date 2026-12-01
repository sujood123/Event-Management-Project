import apiClient from './client';
import type { AttendanceStatus, BookingItem, BookingStatus, PagedResult } from '../types';

export interface BookingQueryParams {
  eventId?: string;
  status?: BookingStatus | '';
  search?: string;
  timeframe?: 'upcoming' | 'past' | 'all';
  pageNumber?: number;
  pageSize?: number;
}

export const bookingsApi = {
  createBooking: (eventId: string) =>
    apiClient.post<BookingItem>('/bookings', { eventId }).then((r) => r.data),

  cancelBooking: (id: string) =>
    apiClient.post<BookingItem>(`/bookings/${id}/cancel`).then((r) => r.data),

  getMyBookings: (params: BookingQueryParams = {}) => {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, v]) => v !== '' && v !== undefined && v !== null)
    );
    return apiClient
      .get<PagedResult<BookingItem>>('/bookings/my', { params: cleanParams })
      .then((r) => r.data);
  },

  getMyActiveBookingForEvent: async (eventId: string): Promise<BookingItem | null> => {
    const res = await apiClient.get<BookingItem>(`/bookings/my/event/${eventId}`, {
      validateStatus: (s) => s === 200 || s === 204,
    });
    return res.status === 204 ? null : res.data;
  },

  getBookings: (params: BookingQueryParams = {}) => {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, v]) => v !== '' && v !== undefined && v !== null)
    );
    return apiClient
      .get<PagedResult<BookingItem>>('/bookings', { params: cleanParams })
      .then((r) => r.data);
  },

  getEventWaitlist: (eventId: string) =>
    apiClient.get<BookingItem[]>(`/events/${eventId}/waitlist`).then((r) => r.data),

  updateAttendance: (bookingId: string, attendanceStatus: AttendanceStatus) =>
    apiClient
      .patch<BookingItem>(`/bookings/${bookingId}/attendance`, { attendanceStatus })
      .then((r) => r.data),
};
