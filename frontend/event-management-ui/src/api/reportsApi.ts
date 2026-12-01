import apiClient from './client';
import type { ParticipantReportRow, ReportsOverviewData } from '../types';

export const reportsApi = {
  getOverview: () =>
    apiClient.get<ReportsOverviewData>('/reports/overview').then((r) => r.data),

  getEventParticipants: (eventId: string) =>
    apiClient
      .get<ParticipantReportRow[]>(`/reports/events/${eventId}/participants`)
      .then((r) => r.data),
};
