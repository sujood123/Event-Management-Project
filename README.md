# EMS Pvt. Ltd. — Full-Stack Event Management System

A full-stack **Event Management System** for **EMS Pvt. Ltd.** built on the **Wipro COE .NET Full-Stack Capstone** scenario using **ASP.NET Core 10 LTS Web API (Clean Architecture)**, **Entity Framework Core + Microsoft SQL Server**, **ASP.NET Core Identity + JWT**, **React + TypeScript + Vite + Tailwind CSS**, and **GitHub Actions CI/CD for Microsoft Azure**.

- **GitHub Repository**: https://github.com/sujood123/Event-Management-Project

---

## Architecture & Documentation

- [System Architecture & Mermaid Diagram](docs/architecture.md)
- [Database Design & Mermaid ER Diagram](docs/database-design.md)
- [REST API Reference](docs/api-documentation.md)
- [Test Cases & Verification Matrix](docs/test-cases.md)
- [Azure Deployment & CI/CD Guide](docs/azure-deployment.md)
- [Technical Presentation (9-Slide HTML Deck)](docs/presentation.html)

## Project Structure

```text
Event-Management-Project/
├── .github/workflows/
│   └── ci-cd-azure.yml                  # Automated .NET 10 + React CI & Azure CD pipeline
├── backend/
│   ├── EventManagementSystem.sln
│   ├── EventManagement.Domain/          # Core entities, enums, role constants (zero dependencies)
│   ├── EventManagement.Application/     # DTOs, interfaces, FluentValidation, custom exceptions
│   ├── EventManagement.Infrastructure/  # EF Core DbContext, Identity, migrations, services
│   ├── EventManagement.API/             # REST controllers, JWT auth, Swagger, middleware
│   └── EventManagement.Tests/           # 42 xUnit unit & WebApplicationFactory HTTP tests
├── frontend/
│   └── event-management-ui/             # React + TypeScript + Vite + Tailwind CSS SPA
├── docs/
│   ├── architecture.md
│   ├── database-design.md
│   ├── api-documentation.md
│   ├── azure-deployment.md
│   ├── test-cases.md
│   ├── presentation.html
│   └── screenshots/
└── README.md
```

---

## Key Features Implemented

1. **Authentication & RBAC (`SuperAdmin`, `EventOrganiser`, `Participant`)**
   - Registration, login, logout, profile updates, password change, forgot/reset password, and role-protected routes/endpoints.
2. **Event, Category & Ticket Pricing Management**
   - Create, edit, delete, publish, unpublish, cancel, and complete events with ticket pricing (`₹`), capacity limits, category management, search, filter, sort, and pagination.
3. **Order Summary, Payment Deduction & Concurrency-Safe Booking**
   - Dedicated Order Summary & Checkout flow (`EMS Wallet`, `UPI`, `Card`) with transaction receipt and booking reference (`EVT-2026-...`).
   - Duplicate booking prevention (application check + SQL Server filtered unique index `WHERE [Status] <> 2`).
   - Overbooking protection via `Serializable` transactions wrapped in EF Core `CreateExecutionStrategy()`, `RowVersion` optimistic concurrency retries, and SQL Server `MaxCapacity` check constraint.
   - Automatic FIFO promotion of the #1 waitlisted participant when a confirmed booking is cancelled.
4. **In-App Notifications & Reminders**
   - Automated notifications on booking confirmation, cancellation, waitlist join, waitlist promotion, and event cancellation, plus organiser-triggered event reminders.
5. **Role-Specific Dashboards, Attendance & Reports**
   - Dedicated server-side dashboards for `SuperAdmin`, `EventOrganiser`, and `Participant`.
   - Attendance tracking (`Pending`, `Present`, `Absent`), event capacity utilisation analytics, participant roster view, and CSV export.

---

## Local Setup & Running the Application

### 1. Clone the Repository

```bash
git clone https://github.com/sujood123/Event-Management-Project.git
cd Event-Management-Project
```

### 2. Start SQL Server (Docker / Azure SQL Edge)

```bash
docker run -e 'ACCEPT_EULA=Y' -e 'MSSQL_SA_PASSWORD=<YOUR_STRONG_PASSWORD>' \
  -p 14333:1433 --name sqlserver-events --restart unless-stopped -d mcr.microsoft.com/azure-sql-edge
```

### 3. Configure Backend Secrets & Database

```bash
cd backend/EventManagement.API
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1,14333;Database=EventManagementDb;User Id=sa;Password=<YOUR_STRONG_PASSWORD>;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:SecretKey" "<YOUR_32_PLUS_CHAR_RANDOM_SECRET_KEY>"
dotnet user-secrets set "SeedAdmin:Email" "superadmin@emspvtltd.com"
dotnet user-secrets set "SeedAdmin:Password" "<YOUR_STRONG_ADMIN_PASSWORD>"
dotnet user-secrets set "SeedDatabaseOnStartup" "true"
```

Apply EF Core migrations (also auto-applied on startup in Development):

```bash
cd backend
dotnet ef database update --project EventManagement.Infrastructure --startup-project EventManagement.API
```

### 4. Run the Backend API

```bash
cd backend/EventManagement.API
dotnet run --launch-profile http
```

Swagger UI is available at `http://localhost:5289/swagger`.

### 5. Run the React Frontend

```bash
cd frontend/event-management-ui
cp .env.example .env
# Ensure VITE_API_BASE_URL matches the API URL (default: http://localhost:5289/api)
npm install
npm run dev
```

Open `http://localhost:5173` in your browser.

### 6. Run Automated Tests

```bash
# Backend xUnit + HTTP Integration Tests (42 tests)
cd backend
dotnet test EventManagementSystem.sln

# Frontend Type-Check, Production Build & Lint
cd frontend/event-management-ui
npm run build && npm run lint
```

