# Leave Manager

A small full stack app for managing employee leave. Employees apply for leave and track their balance. Managers approve or reject requests. The backend is an ASP.NET Core 8 Web API with SQL Server (Entity Framework Core) and JWT login. The frontend is plain HTML, CSS and JavaScript served by the same project, so there is nothing else to install.

![Demo](docs/demo.svg)

This app needs a .NET and SQL Server host, so there is no live link. Run it locally with the steps below.

## What it does

- Sign in with email and password (passwords are hashed with PBKDF2, login returns a JWT)
- Two roles: Employee and Manager, enforced on the API
- Apply for Annual, Sick or Casual leave
- Working days are counted Monday to Friday, weekends are skipped
- Rules checked on the server: no past dates, end after start, no overlap with another pending or approved request, annual leave cannot exceed the balance
- Managers see all requests, filter by status, and approve or reject with a note. They cannot review their own request
- Approving annual leave deducts the balance. Cancelling approved annual leave before it starts gives the days back
- Works on a laptop and on a phone
- Swagger page for trying the API (use the Authorize button with the token from login)

## Endpoints

| Method | Route | Who |
| --- | --- | --- |
| POST | /api/auth/register | anyone, creates an employee |
| POST | /api/auth/login | anyone |
| GET | /api/leaves/summary | signed in user |
| GET | /api/leaves/mine | signed in user |
| POST | /api/leaves | signed in user |
| POST | /api/leaves/{id}/cancel | owner of the request |
| GET | /api/leaves?status= | manager |
| POST | /api/leaves/{id}/review | manager |

## Tech

- C#, .NET 8, ASP.NET Core Web API
- SQL Server with Entity Framework Core 8 (code first, indexes, foreign keys)
- JWT bearer authentication and role based authorization
- HTML, CSS and JavaScript (fetch API), no framework
- xUnit unit tests and API tests
- Swagger (Swashbuckle)

## Run it

You need the .NET 8 SDK and SQL Server (LocalDB or any instance).

```
dotnet run --project src/LeaveManager.Api
```

Open the address printed in the console, for example http://localhost:5000. The database and demo data are created on first run. `database/schema.sql` has the same schema as a plain SQL script.

Demo accounts:

| Role | Email | Password |
| --- | --- | --- |
| Manager | manager@demo.test | Manager@123 |
| Employee | ravi@demo.test | Employee@123 |
| Employee | meena@demo.test | Employee@123 |

The JWT signing key in `appsettings.json` is for local use only. Set your own with the `Jwt__Key` environment variable before deploying anywhere.

No SQL Server available? Use SQLite instead:

```
Database__Provider=Sqlite ConnectionStrings__Default="Data Source=leave.db" dotnet run --project src/LeaveManager.Api
```

## Tests

```
dotnet test
```

Covers the leave rules (working days, overlap, balance), password hashing, and the API (login failure, missing token, manager only endpoints, past dates). The tests use SQLite so they run without SQL Server.

## Project layout

```
src/LeaveManager.Api
  Controllers/   HTTP endpoints
  Services/      leave rules, token creation, password hashing
  Models/        entities
  Dtos/          request and response shapes
  Data/          DbContext and demo data
  wwwroot/       the web page (index.html, style.css, app.js)
tests/LeaveManager.Tests
database/schema.sql
```

## Things I would add next

- Public holidays and half day leave
- Email notification to the manager when a request is made
- Team calendar view
- EF Core migrations instead of creating the database on startup
