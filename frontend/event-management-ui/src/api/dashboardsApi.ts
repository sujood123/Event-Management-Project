import apiClient from './client';
import type {
  AdminDashboardData,
  OrganiserDashboardData,
  ParticipantDashboardData,
} from '../types';

export const dashboardsApi = {
  getAdminDashboard: () =>
    apiClient.get<AdminDashboardData>('/dashboards/admin').then((r) => r.data),

  getOrganiserDashboard: () =>
    apiClient.get<OrganiserDashboardData>('/dashboards/organiser').then((r) => r.data),

  getParticipantDashboard: () =>
    apiClient.get<ParticipantDashboardData>('/dashboards/participant').then((r) => r.data),
};
