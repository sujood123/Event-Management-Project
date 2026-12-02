# Test Cases & Verification Matrix — EMS Pvt. Ltd. Event Management System

All automated tests live in `backend/EventManagement.Tests/` and run via `dotnet test EventManagementSystem.sln`.

| ID | Category | Test Case | Expected Result | Test Class |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | Authentication | Generate JWT token for authenticated user | Token contains `Sub`, `NameIdentifier`, `Email`, `Name`, and `Role` claims | `JwtTokenServiceTests` |
| TC-02 | Authentication | Generate JWT when `SecretKey` < 32 bytes | Throws `InvalidOperationException` | `JwtTokenServiceTests` |
| TC-03 | Authentication | Register new user with valid strong password | Creates `ApplicationUser`, hashes password, assigns `Participant`, returns JWT | `AuthAndUserServiceTests` |
| TC-04 | Authentication | Register with duplicate email | Throws `ConflictException` (`409 Conflict`) | `AuthAndUserServiceTests` |
| TC-05 | Authentication | Login with wrong password | Throws `UnauthorizedException` (`401 Unauthorized`) | `AuthAndUserServiceTests` |
| TC-06 | Authorization | Deactivated user attempts login | Throws `ForbiddenException` (`403 Forbidden`) | `AuthAndUserServiceTests` |
| TC-07 | Authorization | SuperAdmin assigns `EventOrganiser` role | Role updated; user cannot demote self (`400 BadRequest`) | `AuthAndUserServiceTests` |
| TC-08 | Authorization | Participant calls `GET /api/users` or `POST /api/events` | Returns `403 Forbidden`; unauthenticated returns `401 Unauthorized` | `ApiEndToEndTests`, `AuthorizationAttributeTests` |
| TC-09 | Validation | Register or create event with invalid payload | Returns `400 BadRequest` ProblemDetails with field errors | `AuthAndUserValidatorsTests`, `EventValidatorsTests`, `ApiEndToEndTests` |
| TC-10 | Event Mgmt | Create Draft event and transition to Published | Status moves from `Draft` to `Published`; registration opens | `EventServiceTests` |
| TC-11 | Event Mgmt | Different organiser attempts to edit another's event | Throws `ForbiddenException` (`403 Forbidden`) | `EventServiceTests` |
| TC-12 | Event Mgmt | Reduce `MaxCapacity` below `CurrentRegistrationCount` | Throws `BadRequestException` (`400 BadRequest`) | `EventServiceTests` |
| TC-13 | Event Mgmt | Cancel published event with active bookings | Event cancelled, bookings cancelled, `EventCancelled` notifications created | `EventServiceTests` |
| TC-14 | Event Mgmt | Participant searches/filters events | Draft events hidden; Published events returned sorted & paginated | `EventServiceTests` |
| TC-15 | Categories | Duplicate category name or delete in-use category | Throws `ConflictException` (`409 Conflict`) | `EventServiceTests` |
| TC-16 | Booking | Book seat when capacity is available | Booking `Confirmed`, `CurrentRegistrationCount` incremented, `BookingConfirmed` notification created | `BookingServiceTests` |
| TC-17 | Booking | Duplicate booking by same user for same event | Throws `ConflictException` (`409 Conflict`) | `BookingServiceTests` |
| TC-18 | Waitlist | Book seat when event is at `MaxCapacity` | Booking `Waitlisted` at FIFO position `#1`, `#2`; `CurrentRegistrationCount` never exceeds `MaxCapacity` | `BookingServiceTests` |
| TC-19 | Waitlist | Cancel Confirmed booking when waitlist exists | Position `#1` promoted to `Confirmed`, remaining positions re-numbered, `WaitlistPromoted` notification sent | `BookingServiceTests`, `ApiEndToEndTests` |
| TC-20 | Waitlist | Cancel Confirmed booking when waitlist is empty | `CurrentRegistrationCount` decremented; user can re-register later | `BookingServiceTests` |
| TC-21 | Booking | Unrelated user attempts to cancel another user's booking | Throws `ForbiddenException` (`403 Forbidden`) | `BookingServiceTests` |
| TC-22 | Notifications | Mark notification read / mark all read | Updates `IsRead`; another user gets `403 Forbidden` | `NotificationAndReportServiceTests` |
| TC-23 | Notifications | Send event reminders | Sends `EventReminder` only to `Confirmed` participants | `NotificationAndReportServiceTests` |
| TC-24 | Attendance & Reports | Mark attendance (`Present`/`Absent`) and fetch overview | Blocks non-confirmed bookings; calculates attendance & capacity utilisation % accurately | `NotificationAndReportServiceTests`, `ApiEndToEndTests` |
| TC-25 | Dashboards | Fetch Admin, Organiser, and Participant dashboards | Returns accurate role-scoped counts and statistics | `NotificationAndReportServiceTests` |
