export type UserRole = 'SuperAdmin' | 'EventOrganiser' | 'Participant';

export const EventStatus = {
  Draft: 0,
  Published: 1,
  Cancelled: 2,
  Completed: 3,
} as const;
export type EventStatus = (typeof EventStatus)[keyof typeof EventStatus];

export const BookingStatus = {
  Confirmed: 0,
  Waitlisted: 1,
  Cancelled: 2,
} as const;
export type BookingStatus = (typeof BookingStatus)[keyof typeof BookingStatus];

export const AttendanceStatus = {
  Pending: 0,
  Present: 1,
  Absent: 2,
} as const;
export type AttendanceStatus = (typeof AttendanceStatus)[keyof typeof AttendanceStatus];

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  department?: string | null;
  jobTitle?: string | null;
  phoneNumber?: string | null;
  isActive: boolean;
  createdAt: string;
  roles: UserRole[];
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface EventCategory {
  id: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  eventCount: number;
  createdAt: string;
}

export interface EventItem {
  id: string;
  title: string;
  description: string;
  categoryId: string;
  categoryName: string;
  eventDate: string;
  startTime: string;
  endTime: string;
  venue: string;
  imageUrl?: string | null;
  organiserId: string;
  organiserName: string;
  maxCapacity: number;
  price: number;
  currentRegistrationCount: number;
  availableSeats: number;
  waitlistCount: number;
  registrationDeadline: string;
  status: EventStatus;
  statusName: string;
  isRegistrationOpen: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface EventWritePayload {
  title: string;
  description: string;
  categoryId: string;
  eventDate: string;
  startTime: string;
  endTime: string;
  venue: string;
  imageUrl?: string;
  maxCapacity: number;
  price: number;
  registrationDeadline: string;
  publishImmediately?: boolean;
}

export interface BookingItem {
  id: string;
  eventId: string;
  eventTitle: string;
  eventDate: string;
  startTime: string;
  endTime: string;
  venue: string;
  eventPrice: number;
  eventStatus: EventStatus;
  userId: string;
  participantName: string;
  participantEmail: string;
  participantDepartment?: string | null;
  bookingReference: string;
  status: BookingStatus;
  statusName: string;
  waitlistPosition?: number | null;
  attendanceStatus: AttendanceStatus;
  attendanceStatusName: string;
  bookedAt: string;
  cancelledAt?: string | null;
  promotedAt?: string | null;
}

export interface RoleItem {
  id: string;
  name: UserRole;
}

export const NotificationType = {
  BookingConfirmed: 0,
  BookingCancelled: 1,
  WaitlistAdded: 2,
  WaitlistPromoted: 3,
  EventReminder: 4,
  EventCancelled: 5,
} as const;
export type NotificationType = (typeof NotificationType)[keyof typeof NotificationType];

export interface NotificationItem {
  id: string;
  userId: string;
  eventId?: string | null;
  eventTitle?: string | null;
  title: string;
  message: string;
  type: NotificationType;
  typeName: string;
  isRead: boolean;
  readAt?: string | null;
  createdAt: string;
}

export interface AdminDashboardData {
  totalUsers: number;
  totalEvents: number;
  totalBookings: number;
  upcomingEvents: number;
  cancelledEvents: number;
  publishedEvents: number;
  draftEvents: number;
  completedEvents: number;
  roleDistribution: { role: UserRole; count: number }[];
}

export interface OrganiserDashboardData {
  totalEventsCreated: number;
  upcomingEvents: number;
  participantRegistrations: number;
  availableSeats: number;
  waitlistedParticipants: number;
  eventStats: EventItem[];
}

export interface ParticipantDashboardData {
  upcomingRegisteredCount: number;
  totalBookingsCount: number;
  waitlistedCount: number;
  cancelledCount: number;
  unreadNotificationsCount: number;
  recentBookings: BookingItem[];
}

export interface EventReportItem {
  eventId: string;
  title: string;
  categoryName: string;
  eventDate: string;
  status: EventStatus;
  statusName: string;
  maxCapacity: number;
  confirmedCount: number;
  waitlistedCount: number;
  cancelledCount: number;
  presentCount: number;
  absentCount: number;
  pendingAttendanceCount: number;
  capacityUtilisationPercent: number;
}

export interface ReportsOverviewData {
  totalEvents: number;
  totalConfirmedBookings: number;
  totalWaitlistedBookings: number;
  totalCancelledBookings: number;
  totalPresent: number;
  totalAbsent: number;
  overallCapacityUtilisationPercent: number;
  eventReports: EventReportItem[];
}

export interface ParticipantReportRow {
  bookingId: string;
  bookingReference: string;
  participantName: string;
  participantEmail: string;
  department?: string | null;
  bookingStatus: BookingStatus;
  bookingStatusName: string;
  waitlistPosition?: number | null;
  attendanceStatus: AttendanceStatus;
  attendanceStatusName: string;
  bookedAt: string;
}
