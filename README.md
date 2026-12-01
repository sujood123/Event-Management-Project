# XYZ Events Pvt. Ltd. — Full-Stack Event Management System

A full-stack **Event Management System** built for the **Wipro COE .NET Full-Stack Capstone** scenario using **ASP.NET Core 8 Web API (Clean Architecture)**, **Entity Framework Core + Microsoft SQL Server**, **ASP.NET Core Identity + JWT**, and **React + TypeScript + Vite + Tailwind CSS**.

---

## Architecture & Documentation

- [System Architecture & Mermaid Diagram](docs/architecture.md)
- [Database Design & Mermaid ER Diagram](docs/database-design.md)
- [REST API Reference](docs/api-documentation.md)
- [Test Cases & Verification Matrix](docs/test-cases.md)

## Project Structure

```text
Event management 2/
├── backend/
│   ├── EventManagementSystem.sln
│   ├── EventManagement.Domain/          # Core entities, enums, role constants (zero dependencies)
│   ├── EventManagement.Application/     # DTOs, interfaces, FluentValidation, custom exceptions
│   ├── EventManagement.Infrastructure/  # EF Core DbContext, Identity, migrations, services
│   ├── EventManagement.API/             # REST controllers, JWT auth, Swagger, middleware
│   └── EventManagement.Tests/           # xUnit unit & WebApplicationFactory HTTP integration tests
├── frontend/
│   └── event-management-ui/             # React + TypeScript + Vite + Tailwind CSS SPA
├── docs/
│   ├── architecture.md
│   ├── database-design.md
│   ├── api-documentation.md
│   ├── test-cases.md
│   └── screenshots/
└── README.md
```

---

## Key Features Implemented

1. **Authentication & RBAC (`SuperAdmin`, `EventOrganiser`, `Participant`)**
   - Registration, login, logout, profile updates, password change, forgot/reset password, and role-protected routes/endpoints.
2. **Event & Category Management**
   - Create, edit, delete, publish, unpublish, cancel, and complete events; category management; search, filter, sort, and pagination.
3. **Concurrency-Safe Booking & Automatic FIFO Waitlist**
   - Duplicate booking prevention (application check + SQL Server filtered unique index `WHERE [Status] <> 2`).
   - Overbooking protection via `Serializable` transactions, EF Core `RowVersion` optimistic concurrency retries, and SQL Server `MaxCapacity` check constraint.
   - Automatic promotion of the #1 waitlisted participant when a confirmed booking is cancelled.
4. **In-App Notifications & Reminders**
   - Automated notifications on booking confirmation, cancellation, waitlist join, waitlist promotion, and event cancellation, plus organiser-triggered event reminders.
5. **Role-Specific Dashboards, Attendance & Reports**
   - Dedicated server-side dashboards for `SuperAdmin`, `EventOrganiser`, and `Participant`.
   - Attendance tracking (`Pending`, `Present`, `Absent`), event capacity utilisation analytics, participant roster view, and CSV export.

---

## Local Setup & Running the Application

### 1. Start SQL Server (Docker / Azure SQL Edge on macOS Apple Silicon)

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<YOUR_STRONG_PASSWORD>" \
  -p 1433:1433 --name sqlserver-events -d mcr.microsoft.com/azure-sql-edge
```

### 2. Configure Backend Secrets & Database

```bash
cd backend/EventManagement.API
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=EventManagementDb;User Id=sa;Password=<YOUR_STRONG_PASSWORD>;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:SecretKey" "<YOUR_32_PLUS_CHAR_RANDOM_SECRET_KEY>"
dotnet user-secrets set "SeedAdmin:Email" "superadmin@xyzevents.com"
dotnet user-secrets set "SeedAdmin:Password" "<YOUR_STRONG_ADMIN_PASSWORD>"
dotnet user-secrets set "SeedDatabaseOnStartup" "true"
```

Apply EF Core migrations (optional if `SeedDatabaseOnStartup` is `"true"`):

```bash
cd backend
dotnet ef database update --project EventManagement.Infrastructure --startup-project EventManagement.API
```

### 3. Run the Backend API

```bash
cd backend/EventManagement.API
dotnet run
```
Swagger UI is available in Development at `/swagger`.

### 4. Run the React Frontend

```bash
cd frontend/event-management-ui
cp .env.example .env
# Ensure VITE_API_BASE_URL matches the API URL printed by `dotnet run` (e.g., https://localhost:7001/api or http://localhost:5000/api)
npm install
npm run dev
```

### 5. Run Automated Tests

```bash
# Backend xUnit + HTTP Integration Tests
cd backend
dotnet test EventManagementSystem.sln

# Frontend Type-Check, Production Build & Lint
cd frontend/event-management-ui
npm run build && npm run lint
```
