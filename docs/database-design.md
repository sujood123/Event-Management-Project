# Database Design — EMS Pvt. Ltd. Event Management System

## 1. Entity Relationship Diagram

```mermaid
erDiagram
    AspNetUsers ||--o{ Events : "organises (OrganiserId)"
    AspNetUsers ||--o{ Bookings : "books (UserId)"
    AspNetUsers ||--o{ Notifications : "receives (UserId)"
    AspNetUsers }o--o{ AspNetRoles : "assigned via AspNetUserRoles"
    EventCategories ||--o{ Events : "categorises (CategoryId)"
    Events ||--o{ Bookings : "has (EventId)"
    Events ||--o{ Notifications : "triggers (EventId)"

    AspNetUsers {
        uniqueidentifier Id PK
        nvarchar FullName
        nvarchar Email
        nvarchar UserName
        nvarchar PasswordHash
        nvarchar Department
        nvarchar JobTitle
        bit IsActive
        datetime2 CreatedAt
    }

    AspNetRoles {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar NormalizedName
    }

    EventCategories {
        uniqueidentifier Id PK
        nvarchar Name UK
        nvarchar Description
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Events {
        uniqueidentifier Id PK
        nvarchar Title
        nvarchar Description
        uniqueidentifier CategoryId FK
        datetime2 EventDate
        time StartTime
        time EndTime
        nvarchar Venue
        nvarchar ImageUrl
        uniqueidentifier OrganiserId FK
        int MaxCapacity
        datetime2 RegistrationDeadline
        int CurrentRegistrationCount
        int Status
        rowversion RowVersion
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Bookings {
        uniqueidentifier Id PK
        uniqueidentifier EventId FK
        uniqueidentifier UserId FK
        nvarchar BookingReference UK
        int Status
        int WaitlistPosition
        int AttendanceStatus
        datetime2 BookedAt
        datetime2 CancelledAt
        datetime2 PromotedAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Notifications {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        uniqueidentifier EventId FK
        nvarchar Title
        nvarchar Message
        int Type
        bit IsRead
        datetime2 ReadAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
```

## 2. Integrity & Concurrency Safeguards
- **Duplicate Booking Prevention**: Filtered unique index on `Bookings(EventId, UserId) WHERE [Status] <> 2` prevents simultaneous or repeated active registrations while preserving cancelled history and allowing re-registration.
- **Overbooking Protection**: `Events.RowVersion` (`rowversion` optimistic concurrency token) + SQL Server check constraint `CK_Events_RegistrationCount_Bounds` (`[CurrentRegistrationCount] >= 0 AND [CurrentRegistrationCount] <= [MaxCapacity]`).
- **Referential Integrity**: `Restrict` delete behavior on `Events -> EventCategories`, `Events -> AspNetUsers`, `Bookings -> Events`, and `Bookings -> AspNetUsers` to preserve historical audit records and avoid SQL Server multiple cascade path errors.
