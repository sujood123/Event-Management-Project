import apiClient from './client';
import type { AuthResponse, UserProfile } from '../types';

export interface RegisterPayload {
  fullName: string;
  email: string;
  password: string;
  confirmPassword: string;
  department?: string;
  jobTitle?: string;
  phoneNumber?: string;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export interface UpdateProfilePayload {
  fullName: string;
  department?: string;
  jobTitle?: string;
  phoneNumber?: string;
}

export interface ChangePasswordPayload {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}

export const authApi = {
  register: (payload: RegisterPayload) =>
    apiClient.post<AuthResponse>('/auth/register', payload).then((r) => r.data),

  login: (payload: LoginPayload) =>
    apiClient.post<AuthResponse>('/auth/login', payload).then((r) => r.data),

  logout: () => apiClient.post('/auth/logout').then((r) => r.data),

  getProfile: () => apiClient.get<UserProfile>('/auth/me').then((r) => r.data),

  updateProfile: (payload: UpdateProfilePayload) =>
    apiClient.put<UserProfile>('/auth/me', payload).then((r) => r.data),

  changePassword: (payload: ChangePasswordPayload) =>
    apiClient.post('/auth/change-password', payload).then((r) => r.data),

  forgotPassword: (email: string) =>
    apiClient
      .post<{ message: string; resetToken?: string | null }>('/auth/forgot-password', { email })
      .then((r) => r.data),

  resetPassword: (payload: {
    email: string;
    token: string;
    newPassword: string;
    confirmNewPassword: string;
  }) => apiClient.post('/auth/reset-password', payload).then((r) => r.data),
};
