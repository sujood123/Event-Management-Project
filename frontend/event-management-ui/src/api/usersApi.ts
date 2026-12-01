import apiClient from './client';
import type { PagedResult, RoleItem, UserProfile, UserRole } from '../types';

export interface UserQueryParams {
  search?: string;
  role?: UserRole | '';
  isActive?: boolean | '';
  pageNumber?: number;
  pageSize?: number;
}

export const usersApi = {
  getUsers: (params: UserQueryParams = {}) => {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, v]) => v !== '' && v !== undefined && v !== null)
    );
    return apiClient
      .get<PagedResult<UserProfile>>('/users', { params: cleanParams })
      .then((r) => r.data);
  },

  assignRole: (userId: string, role: UserRole) =>
    apiClient.put<UserProfile>(`/users/${userId}/role`, { role }).then((r) => r.data),

  updateStatus: (userId: string, isActive: boolean) =>
    apiClient.patch<UserProfile>(`/users/${userId}/status`, { isActive }).then((r) => r.data),

  getRoles: () => apiClient.get<RoleItem[]>('/roles').then((r) => r.data),
};
