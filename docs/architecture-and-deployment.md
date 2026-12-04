# Architecture & Deployment Reference

## 1. Architecture Overview

- **Frontend (`web/`)**: React 18 + Vite single-page application using plain CSS (no UI framework or charting library).
- **Backend (`api/EventManagement.Api/`)**: ASP.NET Core 8 Web API with JWT Bearer authentication, ASP.NET Identity `PasswordHasher<User>`, and Entity Framework Core + SQLite.
- **Tests (`api/EventManagement.Tests/`)**: xUnit unit and integration tests covering capacity enforcement, duplicate booking prevention, seat release on cancellation, and role-based access control.

## 2. Database Schema & Invariants

- **Users**: `Id` (Guid PK), `Name`, `Email` (unique), `PasswordHash`, `Role` (`SuperAdmin`, `Organiser`, `Participant`).
- **Events**: `Id` (Guid PK), `Title` (max 150), `Description`, `Category`, `Date` (UTC future date on creation), `Venue`, `Capacity` (>= 1), `SeatsBooked` (0..Capacity), `Status` (`Draft`, `Published`, `Cancelled`), `OrganiserId` (FK to `Users`).
- **Bookings**: `Id` (Guid PK), `EventId` (FK to `Events`), `UserId` (FK to `Users`), `Status` (`Active`, `Cancelled`), `CreatedAt`, `CancelledAt`.
- **Unique Index**: Filtered unique index on `Bookings (EventId, UserId) WHERE "Status" = 'Active'` prevents duplicate active bookings at the database level while keeping cancelled bookings in history.
- **Transactional Capacity Guard**: `BookingService.BookSeatAsync` wraps seat verification and increment inside a database transaction using a conditional `UPDATE` (`SeatsBooked < Capacity AND Status = 'Published'`), ensuring `SeatsBooked` never exceeds `Capacity` or drops below `0`.

## 3. Single-App-Service Azure Hosting Model

During CD (`cd-azure.yml`), `web/dist` is copied into `api/EventManagement.Api/wwwroot`. ASP.NET Core serves:
- `/api/*` -> Web API controllers
- `/health` -> Health check returning `200 OK`
- `/*` -> React SPA (`index.html`)

This allows running the entire full-stack application on a single **Azure App Service Free (F1)** plan.
