# Meridian Events — Event Management System (Capstone Project)

**Author:** Yuvraj Singh

A full-stack Event Management System built for **Meridian Events Pvt Ltd** to replace manual Excel sheets, emails, and Teams messages with role-based access control, JWT authentication, transactional seat capacity enforcement, booking history, and reporting dashboards.

---

## Tech Stack

- **Backend:** ASP.NET Core 8 Web API (C#)
- **Authentication:** JWT Bearer tokens + ASP.NET Identity `PasswordHasher<User>`
- **Database:** SQLite via Entity Framework Core 8 (zero external database server required locally)
- **Frontend:** React 18 (Vite) with plain CSS (no UI or chart libraries)
- **Testing:** xUnit + `Microsoft.AspNetCore.Mvc.Testing` (in-memory & temp SQLite integration tests)
- **CI/CD:** GitHub Actions (`.github/workflows/ci.yml` and `.github/workflows/cd-azure.yml`)
- **Hosting:** Azure App Service (Free F1 tier) serving both the API and the React build

---

## Repository Structure

```text
event-management-system/
├── api/
│   ├── EventManagement.sln
│   ├── EventManagement.Api/
│   │   ├── Controllers/          # Auth, Events, Bookings, Users, Reports
│   │   ├── Data/                 # AppDbContext, DbInitializer (seeds SuperAdmin)
│   │   ├── DTOs/                 # Request & response records
│   │   ├── Extensions/           # ClaimsPrincipal helpers
│   │   ├── Models/               # User, Event, Booking entities & constants
│   │   ├── Services/             # JwtTokenService, BookingService (transactions)
│   │   ├── Program.cs            # DI, JWT, SQLite init, /health, SPA fallback
│   │   ├── appsettings.json
│   │   └── appsettings.Development.json
│   └── EventManagement.Tests/
│       ├── BookingServiceTests.cs # Capacity, duplicate, cancellation unit tests
│       └── ApiIntegrationTests.cs # End-to-end HTTP, JWT, and role tests
├── web/
│   ├── index.html
│   ├── package.json
│   ├── vite.config.js            # Proxies /api and /health to ASP.NET Core
│   └── src/
│       ├── App.jsx
│       ├── api.js
│       ├── auth.jsx
│       ├── styles.css
│       └── pages/                # Auth, BrowseEvents, MyBookings, Organiser, EventBookings, AdminUsers, Dashboard
├── docs/
│   └── architecture-and-deployment.md
├── .github/
│   └── workflows/
│       ├── ci.yml                # Build + test on push & PR (main, develop)
│       └── cd-azure.yml          # Build React + publish API + deploy on push to main
├── .gitignore
└── README.md
```

---

## Roles & Permissions

| Action | SuperAdmin | Organiser | Participant |
| --- | :---: | :---: | :---: |
| Register (`Participant` only) / Login | Yes | Yes | Yes |
| Browse published events | Yes | Yes | Yes |
| Create draft event | Yes | Yes | No |
| Edit own event | Yes | Yes | No |
| Edit any event | Yes | No | No |
| Publish / Cancel event | Any event | Own events | No |
| Delete event (only if 0 active bookings) | Any event | Own events | No |
| Book a seat on published event | No | No | Yes |
| View own booking history | No | No | Yes |
| Cancel booking | Any booking | Bookings on own events | Own bookings |
| View participants for an event | Any event | Own events | No |
| View reports / dashboard | All events | Own events | No |
| List users & change user roles | Yes | No | No |

> Note: Public registration (`POST /api/auth/register`) always creates a **Participant**. To create an **Event Organiser**, log in as **SuperAdmin**, open **Users**, and change the user's role dropdown from `Participant` to `Organiser` (the user should then log out and log back in to get a fresh JWT with their new role).

---

## Prerequisites

Install these tools on your machine before running locally:

1. **.NET 8 SDK**: <https://dotnet.microsoft.com/download/dotnet/8.0>
   - Verify: `dotnet --version`
2. **Node.js 20 LTS (includes npm)**: <https://nodejs.org/>
   - Verify: `node -v` and `npm -v`
3. **Git**: <https://git-scm.com/>
   - Verify: `git --version`

---

## Local Setup & Running the App

### 1. Run the Backend API (`api/`)

Open a terminal in the project root:

```bash
cd api
dotnet restore
dotnet run --project EventManagement.Api --urls http://localhost:5000
```

- On first startup in Development mode (`ASPNETCORE_ENVIRONMENT=Development`, default with `dotnet run`), `DbInitializer` creates `data/events-dev.db` and seeds the initial **SuperAdmin** account from `appsettings.Development.json`:
  - **Name:** `Yuvraj Singh`
  - **Email:** `admin@meridianevents.com`
  - **Password:** `Admin@123!`
- Health check: <http://localhost:5000/health>
- Swagger UI (Development): <http://localhost:5000/swagger>

### 2. Run the React Frontend (`web/`)

Open a **second terminal** in the project root:

```bash
cd web
npm install
npm run dev
```

Open <http://localhost:5173> in your browser. Vite automatically proxies `/api` and `/health` requests to `http://localhost:5000`.

### 3. Run Unit & Integration Tests

```bash
cd api
dotnet test EventManagement.sln --configuration Release
```

The test suite verifies:
- `GET /health` returns HTTP `200`
- Register, Login, JWT generation, and role enforcement (`403 Forbidden` on unauthorized routes)
- Capacity control: last seat succeeds, next booking is refused with `409` (`"event full"`), `SeatsBooked` never exceeds `Capacity`
- Duplicate active booking prevention (`409` `"already booked"` + database filtered unique index)
- Cancellation frees a seat immediately, never drops `SeatsBooked` below `0`, and preserves booking history
- Event deletion blocked when active bookings exist (`409`) and allowed when none exist (`204`)

---

## How to Operate the Application (User Guide)

### Step 1: Super Admin Setup & Role Assignment
1. Open the web app and click **Sign in**.
2. Log in with the seeded SuperAdmin (`admin@meridianevents.com` / `Admin@123!`).
3. Register another user (or have a participant register via **Register (Participant)**), e.g., `organiser@meridianevents.com`.
4. As SuperAdmin, go to **Users** and change that user's role dropdown from `Participant` to `Organiser`.

### Step 2: Event Organiser Workflow
1. Log in as the **Organiser** account.
2. Go to **Manage**:
   - Fill out **Title**, **Category** (optional), **Date & Time** (must be in the future), **Venue**, and **Capacity** (`>= 1`).
   - Click **Create Draft** — new events start as `Draft` and are hidden from participants.
   - Click **Edit** to adjust event details (capacity cannot be set lower than `SeatsBooked`).
   - Click **Publish** to make the event visible on **Events**.
   - Click **Bookings (N)** to view the participant list (`Name`, `Email`, `Booking Date`, `Status`) or cancel a participant's booking if needed.
   - Click **Cancel** to mark an event `Cancelled` (it remains visible with `Cancelled` status).
   - Click **Delete** (only available when `SeatsBooked === 0`) to remove an unused event.
3. Go to **Dashboard** to view total participants, total events, total active bookings, and the per-event seat breakdown table.

### Step 3: Participant Workflow
1. Click **Sign in** and switch to **Register (Participant)** to create a Participant account.
2. On **Events**, filter by category (optional) and click **Book Seat** on a published event with seats available.
3. Try clicking **Book Seat** on an event you already booked (button shows **Already Booked**; API enforces `409 "already booked"`).
4. When the last seat is taken, other participants see **Event Full** (API enforces `409 "event full"`).
5. Open **My Bookings** to view both `Active` and `Cancelled` bookings, and click **Cancel** on an active booking to immediately release the seat back into the available pool.

---

## API Endpoints Reference

| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| `GET` | `/health` | Public | Health check (`200 OK`) |
| `POST` | `/api/auth/register` | Public | Register a Participant account |
| `POST` | `/api/auth/login` | Public | Authenticate and receive JWT |
| `GET` | `/api/events` | Public | List `Published` events (`?category=` optional) |
| `GET` | `/api/events/{id}` | Public (Draft/Cancelled: Owner/Admin) | Get event details with `seatsLeft` |
| `GET` | `/api/events/manage` | `Organiser`, `SuperAdmin` | List own events (or all for SuperAdmin) |
| `POST` | `/api/events` | `Organiser`, `SuperAdmin` | Create a `Draft` event |
| `PUT` | `/api/events/{id}` | Owner, `SuperAdmin` | Edit event details |
| `POST` | `/api/events/{id}/publish` | Owner, `SuperAdmin` | Publish event (`Draft` -> `Published`) |
| `POST` | `/api/events/{id}/cancel` | Owner, `SuperAdmin` | Cancel event |
| `DELETE` | `/api/events/{id}` | Owner, `SuperAdmin` | Delete event with `0` active bookings |
| `POST` | `/api/events/{id}/bookings` | `Participant` | Book 1 seat transactionally |
| `DELETE` | `/api/bookings/{id}` | Booking owner, Event owner, `SuperAdmin` | Cancel booking & free seat |
| `GET` | `/api/me/bookings` | `Participant` | View own active & cancelled booking history |
| `GET` | `/api/events/{id}/bookings` | Event owner, `SuperAdmin` | View participants booked for an event |
| `GET` | `/api/users` | `SuperAdmin` | List all users (without password hashes) |
| `PUT` | `/api/users/{id}/role` | `SuperAdmin` | Update a user's role |
| `GET` | `/api/reports/summary` | `Organiser`, `SuperAdmin` | Dashboard totals & per-event table |

---

## Git Branching & GitHub Setup

Follow the repository workflow required by the spec (`main` + `develop` + feature PRs):

1. Create a new repository on your GitHub account (e.g., `meridian-events-management`).
2. Initialize Git locally and create both `main` and `develop`:
   ```bash
   git init
   git branch -M main
   git add .
   git commit -m "feat: initial full-stack event management system"
   git remote add origin https://github.com/<your-username>/meridian-events-management.git
   git push -u origin main

   git checkout -b develop
   git push -u origin develop
   ```
3. For daily changes, branch off `develop` (e.g., `git checkout -b feature/my-change`), push, and open a **Pull Request** into `develop`.
4. CI (`.github/workflows/ci.yml`) automatically runs on every push and PR to `develop` or `main`, executing `dotnet restore`, `dotnet build -c Release`, `dotnet test`, and `npm run build`.
5. When `develop` is green and ready to deploy, open a Pull Request from `develop` -> `main` and merge it to trigger CD.

---

## Azure App Service (Free F1) Deployment Guide

### 1. Create Azure App Service (Free F1)
1. Sign in to the [Azure Portal](https://portal.azure.com/).
2. Click **Create a resource** -> **Web App**.
3. Configure:
   - **Resource Group:** Create new, e.g., `rg-meridian-events`
   - **Name:** Unique app name, e.g., `meridian-events-yuvraj` (your URL will be `https://meridian-events-yuvraj.azurewebsites.net`)
   - **Publish:** `Code`
   - **Runtime stack:** `.NET 8 (LTS)`
   - **Operating System:** `Linux` (or `Windows`)
   - **Pricing plan:** **Free F1**
4. Click **Review + create** -> **Create**.

### 2. Configure App Service Environment Variables
In your Web App in the Azure Portal, go to **Settings** -> **Environment variables** -> **App settings** and add:

| Name | Value | Notes |
| --- | --- | --- |
| `Jwt__Key` | `<strong-random-string-at-least-32-chars>` | Use a strong production secret; never commit it |
| `Jwt__Issuer` | `MeridianEvents.Api` | Optional (matches default) |
| `Jwt__Audience` | `MeridianEvents.Web` | Optional (matches default) |
| `SeedAdmin__Email` | `admin@meridianevents.com` | Initial SuperAdmin email |
| `SeedAdmin__Password` | `<strong-admin-password>` | Initial SuperAdmin password |
| `SeedAdmin__Name` | `Yuvraj Singh` | Initial SuperAdmin display name |
| `ConnectionStrings__DefaultConnection` | `Data Source=/home/data/events.db` | On Linux App Service, `/home` persists across restarts (`App_Data/events.db` on Windows) |
| `WEBSITES_ENABLE_APP_SERVICE_STORAGE` | `true` | Ensures `/home` storage persists on Linux App Service |

Click **Apply** / **Save** (and restart the App Service if prompted).

### 3. Configure GitHub Secrets for CD
1. In the Azure Portal, open your Web App -> **Overview** -> click **Download publish profile** (saves a `.PublishSettings` XML file).
2. In your GitHub repository, go to **Settings** -> **Secrets and variables** -> **Actions** -> **New repository secret**:
   - `AZURE_WEBAPP_NAME`: your exact Web App name (e.g., `meridian-events-yuvraj`)
   - `AZURE_WEBAPP_PUBLISH_PROFILE`: paste the entire XML contents of the downloaded `.PublishSettings` file

### 4. Deploy & Verify
1. Merge `develop` into `main` (or push to `main`).
2. Watch the **Actions** tab in GitHub until `CD - Deploy to Azure App Service` turns green.
3. Verify live endpoints:
   - `https://<your-app>.azurewebsites.net/health` -> returns `{"status":"Healthy", ...}` (`200 OK`)
   - `https://<your-app>.azurewebsites.net/` -> loads the React UI

---

## 5–10 Minute Demo Walkthrough Checklist

1. **Architecture & Repo (`1 min`):** Show GitHub repo (`main` + `develop` branches), `.github/workflows/`, and green CI/CD runs.
2. **Health Check & Live Azure URL (`30 sec`):** Open `/health` (`200 OK`) and the live Azure App Service URL.
3. **Register & Login (`1.5 min`):** Register a new Participant, show JWT stored and role enforced.
4. **SuperAdmin & Role Promotion (`1.5 min`):** Log in as SuperAdmin, open **Users**, promote a user to `Organiser`.
5. **Organiser Event Lifecycle (`2 min`):** Create a Draft event (capacity `2`), edit it, publish it so it appears on **Events**.
6. **Capacity & Duplicate Booking Rules (`2 min`):**
   - Book seat #1 as Participant A; try booking again -> duplicate blocked.
   - Book seat #2 as Participant B -> last seat booked.
   - Try booking seat #3 as Participant C -> refused (`Event Full`).
   - Cancel Participant A's booking in **My Bookings** -> seat immediately freed and Participant C can book it.
7. **Reports & Tests (`1 min`):** Open **Dashboard** to show updated totals & per-event table, and show `dotnet test` passing.
