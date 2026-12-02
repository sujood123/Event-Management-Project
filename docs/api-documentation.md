# API Documentation — EMS Pvt. Ltd. Event Management System

All protected endpoints require an `Authorization: Bearer <jwt_token>` header.

## Authentication & Profile (`/api/auth`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/auth/register` | `POST` | Public | Register a new `Participant` account and receive a JWT. | `201`, `400`, `409` |
| `/api/auth/login` | `POST` | Public | Authenticate user credentials and return a JWT + profile. | `200`, `400`, `401`, `403` |
| `/api/auth/logout` | `POST` | Authenticated | Acknowledge client logout. | `200`, `401` |
| `/api/auth/me` | `GET` | Authenticated | Fetch the logged-in user's profile and roles. | `200`, `401` |
| `/api/auth/me` | `PUT` | Authenticated | Update the logged-in user's profile fields. | `200`, `400`, `401` |
| `/api/auth/change-password` | `POST` | Authenticated | Change password using current password verification. | `200`, `400`, `401` |
| `/api/auth/forgot-password` | `POST` | Public | Generate a password reset token. | `200`, `400` |
| `/api/auth/reset-password` | `POST` | Public | Reset password using email + reset token. | `200`, `400` |

### Validation Rules (Auth)
- `RegisterRequestDto`: `FullName` required (max 150), `Email` valid email, `Password` >= 8 chars with uppercase, lowercase, digit, and special character; `ConfirmPassword` must match `Password`.
- `LoginRequestDto`: valid `Email`, non-empty `Password`.
- `ChangePasswordDto`: `NewPassword` meets password complexity and differs from `CurrentPassword`.

## User & Role Management (`/api/users`, `/api/roles`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/users` | `GET` | `SuperAdmin` | Paginated user list with `search`, `role`, and `isActive` filters. | `200`, `401`, `403` |
| `/api/users/{id}` | `GET` | `SuperAdmin` | Get single user profile and assigned roles. | `200`, `401`, `403`, `404` |
| `/api/users/{id}/role` | `PUT` | `SuperAdmin` | Assign role (`SuperAdmin`, `EventOrganiser`, or `Participant`). | `200`, `400`, `401`, `403`, `404` |
| `/api/users/{id}/status` | `PATCH` | `SuperAdmin` | Activate or deactivate a user account. | `200`, `400`, `401`, `403`, `404` |
| `/api/roles` | `GET` | `SuperAdmin` | List all available system roles. | `200`, `401`, `403` |

## Event Categories (`/api/categories`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/categories` | `GET` | Public | List active categories (`includeInactive=true` for Organiser/Admin). | `200` |
| `/api/categories/{id}` | `GET` | Public | Get single event category. | `200`, `404` |
| `/api/categories` | `POST` | `SuperAdmin`, `EventOrganiser` | Create a new event category. | `201`, `400`, `409` |
| `/api/categories/{id}` | `PUT` | `SuperAdmin`, `EventOrganiser` | Update category name, description, or active status. | `200`, `400`, `404`, `409` |
| `/api/categories/{id}` | `DELETE` | `SuperAdmin`, `EventOrganiser` | Delete unused category (returns `409` if referenced by events). | `204`, `404`, `409` |

## Events (`/api/events`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/events` | `GET` | Public / Role-scoped | Search, filter (`categoryId`, `status`, `timeframe`, `dateFrom`, `dateTo`, `hasAvailableSeats`, `myEventsOnly`), sort, and paginate events. | `200` |
| `/api/events/{id}` | `GET` | Public / Owner / Admin | Get full event details (Draft/Cancelled restricted to Owner or SuperAdmin). | `200`, `403`, `404` |
| `/api/events` | `POST` | `SuperAdmin`, `EventOrganiser` | Create an event (Draft or immediate Publish). | `201`, `400`, `401`, `403` |
| `/api/events/{id}` | `PUT` | `SuperAdmin`, `EventOrganiser` (owner) | Edit event details; blocks capacity reduction below current registrations. | `200`, `400`, `403`, `404` |
| `/api/events/{id}` | `DELETE` | `SuperAdmin`, `EventOrganiser` (owner) | Delete event with no active/waitlisted bookings. | `204`, `400`, `403`, `404` |
| `/api/events/{id}/publish` | `POST` | `SuperAdmin`, `EventOrganiser` (owner) | Publish a Draft event with valid future date & deadline. | `200`, `400`, `403`, `404` |
| `/api/events/{id}/unpublish` | `POST` | `SuperAdmin`, `EventOrganiser` (owner) | Revert Published event to Draft (only when 0 active bookings). | `200`, `400`, `403`, `404` |
| `/api/events/{id}/cancel` | `POST` | `SuperAdmin`, `EventOrganiser` (owner) | Cancel event, cancel active/waitlisted bookings, and notify attendees. | `200`, `400`, `403`, `404` |
| `/api/events/{id}/complete` | `POST` | `SuperAdmin`, `EventOrganiser` (owner) | Mark a Published event as Completed. | `200`, `400`, `403`, `404` |

### Validation Rules (Events & Categories)
- `CreateEventDto` / `UpdateEventDto`: `Title` required (max 200), `Description` required (max 4000), `Venue` required (max 300), `MaxCapacity` between `1` and `50,000`, `EventDate >= today`, `EndTime > StartTime`, `RegistrationDeadline` in future and `<= EventDate + StartTime`.

## Bookings & Waitlist (`/api/bookings`, `/api/events/{eventId}/waitlist`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/bookings` | `POST` | Authenticated | Register for a published event; auto-waitlists when full. | `201`, `400`, `404`, `409` |
| `/api/bookings/{id}/cancel` | `POST` | Owner / Organiser / Admin | Cancel booking and automatically promote #1 waitlisted user. | `200`, `400`, `403`, `404` |
| `/api/bookings/my` | `GET` | Authenticated | Paginated booking history for the logged-in user. | `200`, `401` |
| `/api/bookings/my/event/{eventId}` | `GET` | Authenticated | Get the user's active booking for a specific event (`204` if none). | `200`, `204`, `401` |
| `/api/bookings/{id}` | `GET` | Owner / Organiser / Admin | View single booking details. | `200`, `403`, `404` |
| `/api/bookings` | `GET` | `SuperAdmin`, `EventOrganiser` | Paginated bookings (all for Admin, own events for Organiser). | `200`, `403` |
| `/api/events/{eventId}/bookings` | `GET` | `SuperAdmin`, `EventOrganiser` (owner) | List all bookings for a specific event. | `200`, `403` |
| `/api/events/{eventId}/waitlist` | `GET` | `SuperAdmin`, `EventOrganiser` (owner) | View FIFO waitlist queue for an event. | `200`, `403`, `404` |

## Notifications (`/api/notifications`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/notifications` | `GET` | Authenticated | Paginated notifications for the logged-in user (`unreadOnly` filter). | `200`, `401` |
| `/api/notifications/unread-count` | `GET` | Authenticated | Get unread notification count. | `200`, `401` |
| `/api/notifications/{id}/read` | `PATCH` | Owner | Mark a single notification as read. | `200`, `403`, `404` |
| `/api/notifications/read-all` | `POST` | Authenticated | Mark all notifications for the current user as read. | `200`, `401` |
| `/api/events/{eventId}/reminders` | `POST` | `SuperAdmin`, `EventOrganiser` (owner) | Send `EventReminder` notifications to all Confirmed attendees. | `200`, `400`, `403`, `404` |

## Dashboards, Attendance & Reports (`/api/dashboards`, `/api/reports`)

| Endpoint | Method | Required Role | Description | Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `/api/dashboards/admin` | `GET` | `SuperAdmin` | System-wide users, events, bookings, and role distribution stats. | `200`, `403` |
| `/api/dashboards/organiser` | `GET` | `SuperAdmin`, `EventOrganiser` | Organiser KPIs and event-wise statistics. | `200`, `403` |
| `/api/dashboards/participant` | `GET` | Authenticated | Participant upcoming registrations, waitlist/cancelled counts, and notifications badge. | `200`, `401` |
| `/api/bookings/{id}/attendance` | `PATCH` | `SuperAdmin`, `EventOrganiser` (owner) | Record `Pending`, `Present`, or `Absent` attendance for a Confirmed booking. | `200`, `400`, `403`, `404` |
| `/api/reports/overview` | `GET` | `SuperAdmin`, `EventOrganiser` | Event-wise registrations, attendance, cancellations, waitlists, and capacity utilisation. | `200`, `403` |
| `/api/reports/events/{eventId}/participants` | `GET` | `SuperAdmin`, `EventOrganiser` (owner) | Full participant roster for an event. | `200`, `403`, `404` |
