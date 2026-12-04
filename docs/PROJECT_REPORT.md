# Event Management System

> A full-stack web application for managing events through a React frontend and an ASP.NET Core Web API backend.

## Project Overview

The **Event Management System** is intended to provide a centralized web application for event-related workflows. The repository configuration shared during development identifies a React frontend and an ASP.NET Core Web API backend. The backend targets **.NET 8** and uses Entity Framework Core with SQLite.

This document describes the architecture and development setup that can be confirmed from the project configuration currently available. Specific user-facing features, roles, workflows, and API routes should be documented only after they have been verified against the implementation.

## Objectives

- Provide a web-based interface for the event management application.
- Separate the frontend user interface from backend application services.
- Persist application data using Entity Framework Core and SQLite.
- Support token-based authentication using JWT Bearer authentication.
- Automate build and test checks through GitHub Actions.
- Provide a deployment workflow for Microsoft Azure App Service.

## Technology Stack

| Layer | Technology | Confirmed purpose |
|---|---|---|
| Frontend | React, JavaScript | Web user interface |
| Backend | C#, ASP.NET Core Web API, .NET 8 | HTTP API and application logic |
| Data access | Entity Framework Core 8 | Object-relational data access |
| Database | SQLite | Relational data storage |
| Authentication | JWT Bearer | Token-based authentication package is referenced |
| API documentation | Swashbuckle.AspNetCore | OpenAPI/Swagger tooling |
| CI | GitHub Actions | Backend build/test and frontend build workflows |
| Hosting target | Microsoft Azure App Service (Linux) | Deployment target configured in workflow |

## Architecture

The application is organized as a frontend/backend solution:

```text
event-management-system/
├── api/
│   ├── EventManagement.sln
│   ├── EventManagement.Api/
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   └── DbInitializer.cs
│   │   └── EventManagement.Api.csproj
│   └── EventManagement.Tests/
├── web/
├── .github/
│   └── workflows/
│       ├── ci.yml
│       └── cd-azure.yml
└── README.md
```

The paths above reflect the repository paths visible in the development session. Additional source files and directories may exist.

### Request flow

1. A user interacts with the React frontend.
2. The frontend sends HTTP requests to the ASP.NET Core Web API.
3. The API executes application logic and uses Entity Framework Core for data access.
4. SQLite is configured as the database provider.
5. The API returns an HTTP response to the frontend.

> The exact endpoints, entity relationships, and implemented business workflows must be confirmed from the source code before being added to this report.

## Backend Configuration

The API project file identifies:

- Target framework: `net8.0`
- `Microsoft.AspNetCore.Authentication.JwtBearer` version `8.0.11`
- `Microsoft.EntityFrameworkCore.Design` version `8.0.11`
- `Microsoft.EntityFrameworkCore.Sqlite` version `8.0.11`
- `Swashbuckle.AspNetCore` version `6.6.2`

The repository also contains `AppDbContext.cs` and `DbInitializer.cs` under `api/EventManagement.Api/Data/`.

## Frontend

The deployment workflow builds the frontend from the `web` directory using:

```bash
npm install --no-audit --no-fund
npm run build
```

The workflow then copies the generated `web/dist/` output into the API project's `wwwroot` directory. This indicates that the deployment package is configured to serve the built frontend alongside the API.

## Authentication and Security

The API project references the JWT Bearer authentication package. This confirms that JWT authentication support is included as a dependency; it does not, by itself, prove which routes are protected or how tokens are issued.

Before production use:

- Keep signing keys, database credentials, and deployment secrets out of source control.
- Store sensitive configuration in environment variables or the hosting platform's secret configuration.
- Use HTTPS for deployed traffic.
- Validate and authorize requests on the server.
- Review token expiry, issuer, audience, and signing-key validation settings.
- Avoid committing real credentials or publish profiles to the repository.

## Database

SQLite is included as the Entity Framework Core provider. The application contains a data context and a database initializer.

The detailed schema, tables, columns, relationships, migrations, and seed data are not described here because they must be verified from the actual entity and migration files.

## Local Development Setup

### Prerequisites

- .NET 8 SDK
- Node.js and npm
- Git
- An IDE or editor suitable for C# and React development

### Clone the repository

```bash
git clone https://github.com/yuvrajsinghchouhan1010/event-management-system.git
cd event-management-system
```

### Run the backend

```bash
cd api
dotnet restore EventManagement.sln
dotnet build EventManagement.sln
dotnet run --project EventManagement.Api/EventManagement.Api.csproj
```

Use the URL printed by the .NET application. The actual local port depends on the launch configuration.

### Run the frontend

In a separate terminal:

```bash
cd web
npm install
npm run dev
```

Use the local URL printed by the frontend development server. If the frontend requires an API base URL, configure it according to the environment-variable names used in the source code.

## Testing

The CI workflow includes backend restore, Release build, and test commands:

```bash
dotnet restore api/EventManagement.sln
dotnet build api/EventManagement.sln --configuration Release --no-restore
dotnet test api/EventManagement.sln --configuration Release --no-build --verbosity normal
```

The CI workflow also installs frontend dependencies and runs the frontend production build.

A successful CI run should be verified in the repository's GitHub Actions tab. The presence of a workflow file alone does not establish that the latest run passed.

## Continuous Integration and Deployment

### Continuous Integration

The workflow `.github/workflows/ci.yml` is configured for pushes and pull requests targeting `main` and `develop`. It defines backend and frontend checks.

### Azure Deployment

The workflow `.github/workflows/cd-azure.yml` is configured to:

1. Check out the repository.
2. Set up Node.js 20.
3. Build the React frontend.
4. Copy the frontend build into the API `wwwroot` directory.
5. Set up .NET 8.
6. Restore and test the API solution.
7. Publish the API for `linux-x64` as a self-contained application.
8. Deploy the publish output to Azure App Service using GitHub Actions secrets.

The deployment workflow expects these GitHub Actions secrets:

- `AZURE_WEBAPP_NAME`
- `AZURE_WEBAPP_PUBLISH_PROFILE`

Do not put secret values in this document or commit them to the repository.

### Deployment troubleshooting note

During the deployment troubleshooting session, Azure App Service Diagnostics reported an application startup failure due to a **.NET Core version mismatch**. The diagnostic identified the site's configured runtime as `10.0.15`, while the API project targets `net8.0`. The deployment workflow was subsequently edited to publish a self-contained `linux-x64` build.

That workflow change was pushed, but a successful deployment and a working public website have not yet been verified. The Azure portal also showed a quota-exceeded status during the troubleshooting session. These are separate items to validate:

- Confirm the latest GitHub Actions deployment workflow completed successfully.
- Confirm the App Service starts and remains available.
- Check the App Service logs if startup still fails.
- Review the App Service plan quota/reset status if Azure reports quota exceeded.
- Verify the application root route and any implemented health endpoint.

## Repository Workflows

| Workflow | Purpose |
|---|---|
| `.github/workflows/ci.yml` | Backend and frontend build/test checks |
| `.github/workflows/cd-azure.yml` | Build, publish, and deploy to Azure App Service |

## Future Improvements

The following are potential improvements, not claims about already implemented functionality:

- Add a verified API endpoint reference with request and response examples.
- Add an ER diagram based on the actual database model.
- Add screenshots of the implemented user interface.
- Document user roles and permissions if supported by the application.
- Add integration and end-to-end tests for critical workflows.
- Add structured logging, monitoring, and production health checks.
- Document backup, recovery, and database migration procedures.
- Add accessibility and responsive-design checks.

## Known Limitations of This Document

This report is based on project configuration and terminal/Azure screenshots shared during development. The complete repository source was not available for inspection while preparing this file. Consequently, exact UI features, API routes, database schema, screenshots, and detailed business rules have intentionally not been invented.

Update those sections after inspecting the implementation so that this document remains an accurate technical record.

## License

Add the project's chosen license here if one has been selected. No license is asserted by this document.
