# Architecture Overview — EMS Pvt. Ltd. Event Management System

## 1. Architectural Style
The backend follows **Clean Architecture** (pragmatic 4-layer separation) paired with a **React + TypeScript (Vite)** Single Page Application (SPA) frontend communicating over RESTful JSON APIs secured with **JWT Bearer Authentication**.

### Layer Responsibilities
- **EventManagement.Domain** (Core): Enterprise entities (`Event`, `EventCategory`, `Booking`, `Notification`), enums (`EventStatus`, `BookingStatus`, `AttendanceStatus`, `NotificationType`), and role constants (`Roles`). Zero external package dependencies.
- **EventManagement.Application**: Use cases, service interfaces, DTOs, FluentValidation rules, pagination/filtering models, and business logic orchestration. Depends only on `Domain`.
- **EventManagement.Infrastructure**: EF Core `ApplicationDbContext` (SQL Server), ASP.NET Core Identity (`ApplicationUser`), repository/unit-of-work implementations, JWT token generator, and database migrations. Depends on `Application` and `Domain`.
- **EventManagement.API**: Thin REST controllers, global exception-handling middleware, Swagger/OpenAPI setup, CORS policy, and Dependency Injection composition root.
- **EventManagement.Tests**: xUnit unit tests covering services, concurrency/capacity validation, waitlist promotion, and role-based restrictions.

## 2. System Architecture Diagram

```mermaid
flowchart LR
    subgraph Client["Frontend SPA (React + TypeScript + Vite)"]
        UI["Pages & Reusable UI Components"]
        Router["React Router + Role Guards"]
        Axios["Axios API Client + JWT Interceptor"]
        UI --> Router --> Axios
    end

    subgraph API["ASP.NET Core 8 Web API (EventManagement.API)"]
        Middleware["Exception & Logging Middleware"]
        AuthN["JWT AuthN + RBAC AuthZ"]
        Controllers["REST Controllers"]
        Swagger["Swagger / OpenAPI"]
        Middleware --> AuthN --> Controllers
    end

    subgraph App["Application Layer (EventManagement.Application)"]
        Services["Business Services & Validators"]
        Interfaces["Repository & Service Interfaces"]
        DTOs["Request / Response DTOs"]
        Services --> Interfaces
    end

    subgraph Domain["Domain Layer (EventManagement.Domain)"]
        Entities["Entities: Event, Category, Booking, Notification"]
        Enums["Enums & Role Constants"]
    end

    subgraph Infra["Infrastructure Layer (EventManagement.Infrastructure)"]
        DbCtx["ApplicationDbContext (EF Core + Identity)"]
        Repos["Data Access & Transaction Handling"]
        Jwt["JWT Token Provider"]
        DbCtx --> Repos
    end

    DB[("Microsoft SQL Server\nEventManagementDb")]

    Axios -->|"HTTPS / JSON + Bearer JWT"| Middleware
    Controllers --> Services
    Services --> Entities
    Infra --> Interfaces
    Repos --> DB
```
