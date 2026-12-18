# Emergency Support System

![CI](https://github.com/fahimkarim01/emergency-support-system/actions/workflows/ci.yml/badge.svg)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

A web platform for coordinating emergency response. A citizen reports an incident, an operator reviews it and offers it to the most suitable responder, the responder accepts and reports progress from the field, and an administrator tracks response times and user activity.

The project is built around the part that is easy to get wrong in dispatch software: a strict incident lifecycle, rules the database enforces under concurrent use, and access control that is checked on every record, not only in the menu.

**Live demo:** http://emergency-support-system.runasp.net (the sign-in page lists the demo accounts and their shared password; the data is fictional and resets itself every few hours)

> This is a portfolio project, not a real emergency service. In an emergency, call your local emergency number.

## Contents

- [Features](#features)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Incident lifecycle](#incident-lifecycle)
- [Data model](#data-model)
- [Security](#security)
- [API](#api)
- [Testing](#testing)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Deployment](#deployment)
- [Known limitations](#known-limitations)
- [Author](#author)
- [License](#license)

## Features

| Role | Capabilities |
|---|---|
| Citizen | Reports an emergency in three steps (type, location, details), shares GPS or an address, follows a live progress tracker, cancels before a responder commits, rates the response |
| Operator | Works a queue sorted by priority and waiting time, confirms or changes category and priority, sees responders ranked by unit match and distance, sends offers, reassigns, closes incidents, adds internal notes, watches open incidents and responder positions on a live map |
| Responder | Toggles availability, accepts or declines offers, moves a job through on the way, on scene and resolved, shares current location |
| Administrator | Creates staff accounts, changes roles, deactivates users, resets passwords, reads response-time and rating reports and the audit log |

Other behaviour worth noting:

- Overdue reports are flagged against a review target that depends on priority.
- Every status change, assignment and note is written to an incident timeline.
- Reporters and staff get in-app notifications, refreshed by polling.
- Demo mode seeds a realistic cast (22 people, 12 live incidents and about 70 historical ones) and resets itself when it goes stale. Demo accounts still sign in with a real password, and in demo mode the user list shows only demo accounts and account changes are switched off.

## Tech stack

| Layer | Choice |
|---|---|
| Runtime | .NET 8, ASP.NET Core MVC with Razor views |
| Data | Entity Framework Core 8, SQL Server (SQLite for automated tests) |
| Identity | ASP.NET Core Identity with integer keys and four roles |
| API | JSON endpoints documented with Swagger |
| Front end | Hand-written CSS design system, Inter (self-hosted), plain JavaScript modules, Leaflet for maps, no build step |
| Tests | xUnit, `WebApplicationFactory` end-to-end tests |
| CI | GitHub Actions: build, test, vulnerable-package check |

## Architecture

The solution is split into three projects plus tests. Dependencies point inwards: `Web` depends on `Data`, and `Data` depends on `Core`. `Core` has no framework dependencies beyond the Identity abstractions.

```mermaid
flowchart LR
    Browser["Browser<br/>Razor pages + JS"] --> Web
    subgraph Web["EmergencySupport.Web"]
        direction TB
        MW["Middleware<br/>security headers, rate limiter, auth"]
        CTRL["Controllers + API"]
        SVC["Services<br/>incident, dispatch, responder,<br/>notification, admin"]
        MW --> CTRL --> SVC
    end
    SVC --> Data
    subgraph Data["EmergencySupport.Data"]
        CTX["AppDbContext<br/>migrations, seed"]
    end
    CTX --> DB[("SQL Server")]
    SVC --> Core
    CTX --> Core
    Core["EmergencySupport.Core<br/>entities, enums, state machine,<br/>priority advisor, geo maths"]
```

```
src/
  EmergencySupport.Core/    entities, enums, IncidentStateMachine, PriorityAdvisor, Geo
  EmergencySupport.Data/    AppDbContext, EF Core migrations, seed and demo data
  EmergencySupport.Web/     controllers, services, Razor views, JSON API, static assets
tests/
  EmergencySupport.Tests/   unit tests and end-to-end tests
```

Design decisions:

- **Services own the rules.** Controllers only translate HTTP into service calls. Services return a `Result` with a failure kind (not found, conflict, invalid), which the controller maps to a status code or a form message.
- **One place for transitions.** `IncidentLifecycle` is the only code that changes an incident's status. It checks `IncidentStateMachine`, writes the timeline event and maps concurrency and unique-index failures to a friendly conflict.
- **Polling instead of WebSockets.** The queue and notification bell refresh every 15 seconds and pause when the tab is hidden. This keeps hosting simple and works on any host.
- **Server-rendered pages.** Razor views keep the first paint fast and the app usable without a build pipeline. JavaScript adds the report stepper, live queue, confirm dialogs and location sharing.

## Incident lifecycle

```mermaid
stateDiagram-v2
    [*] --> Submitted
    Submitted --> Triaged: operator confirms
    Submitted --> Rejected
    Submitted --> Cancelled
    Triaged --> Dispatched: responder accepts
    Triaged --> Rejected
    Triaged --> Cancelled
    Dispatched --> EnRoute
    Dispatched --> Triaged: offer withdrawn
    EnRoute --> OnScene
    EnRoute --> Triaged: responder removed
    OnScene --> Resolved
    Resolved --> Closed
    Closed --> [*]
    Rejected --> [*]
    Cancelled --> [*]
```

Assignments have their own states: Offered, Accepted, Declined, EnRoute, OnScene, Completed and Cancelled.

## Data model

```mermaid
erDiagram
    AppUser ||--o| ResponderProfile : has
    AppUser ||--o{ Incident : reports
    AppUser ||--o{ Notification : receives
    AppUser ||--o{ AuditLog : performs
    Incident ||--o{ IncidentEvent : records
    Incident ||--o{ Assignment : has
    Incident ||--o| Feedback : receives
    ResponderProfile ||--o{ Assignment : works
    Incident {
        int Id
        string ReferenceCode
        string Category
        string Priority
        string Status
        bool InDanger
        double Latitude
        double Longitude
        timestamp RowVersion
    }
    Assignment {
        int Id
        string Status
        datetime OfferedAtUtc
    }
```

Rules the database enforces, in addition to the application checks:

- A filtered unique index allows only one active assignment per responder.
- A second filtered unique index allows only one active assignment per incident.
- `rowversion` columns give optimistic concurrency, so two operators editing the same incident cannot silently overwrite each other.
- A check constraint keeps feedback ratings between 1 and 5.
- Deletes are restricted, so history cannot disappear through a cascade.

## Security

- Passwords are hashed by ASP.NET Core Identity. Accounts lock for 10 minutes after five failed attempts. Deactivated users cannot sign in and their sessions are revalidated every minute.
- Authorization is layered: role policies per area, plus a resource rule (`IncidentAccess`) that decides who may see a given incident. Anything else returns 404, so incident ids cannot be probed.
- Every state-changing request is a POST protected by an anti-forgery token, applied globally.
- Sign-in and report endpoints are rate limited. There is no passwordless or one-click sign-in path, in demo mode or otherwise.
- Responses carry a strict Content-Security-Policy (no inline scripts), `X-Content-Type-Options`, `X-Frame-Options`, a referrer policy and a permissions policy.
- Errors never expose internals: the API returns RFC 7807 problem details and pages show a reference id.
- Administrative actions are written to an audit log.

## API

A small read-only JSON API sits next to the MVC app and uses the same cookie authentication. Unauthenticated calls return 401, not a redirect. Interactive documentation is served at `/api/docs`.

| Endpoint | Purpose |
|---|---|
| `GET /api/v1/incidents` | Incidents reported by the signed-in citizen |
| `GET /api/v1/incidents/{id}` | One incident, subject to the same access rule as the web UI |
| `GET /api/v1/notifications/summary` | Unread count and latest notifications |
| `GET /api/v1/operator/summary` | Queue counters for operators and admins |
| `GET /api/v1/operator/map` | Open incidents and responder positions for the live map |
| `GET /health` | Database check, used by uptime monitors |

## Testing

```
dotnet test
```

72 automated tests run against SQLite, so they need no database server:

- Unit tests for the state machine, priority advisor, distance calculation, median and reference codes.
- End-to-end tests that start the real application and check the role-by-page access matrix, anonymous redirects, API 401 responses, missing anti-forgery tokens, GET requests to mutating routes, access to another user's incident, security headers, failed sign-in, and a full report submission.
- Demo-mode tests: the old one-click sign-in endpoint is gone, demo accounts need their password and are never locked out, demo-mode admins see only demo accounts and cannot change them, the map API is limited to operations staff, and the seed keeps its invariants (one active assignment per responder and per incident, ratings in range, descriptions matching their category) and resets cleanly.

The pipeline in `.github/workflows/ci.yml` builds in Release, runs the tests and fails on high or critical vulnerable packages.

## Getting started

Requirements: the .NET 8 SDK and SQL Server (Express or LocalDB).

```
git clone https://github.com/fahimkarim01/emergency-support-system.git
cd emergency-support-system
dotnet run --project src/EmergencySupport.Web
```

Adjust `ConnectionStrings:Default` in `src/EmergencySupport.Web/appsettings.Development.json` if your server instance is different. The database is created and seeded on first start. In Development, demo mode is on, so the sign-in page lists the demo accounts.

## Configuration

| Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings:Default` | none | Database connection string |
| `Database:Provider` | `SqlServer` | `SqlServer` or `Sqlite` |
| `Database:MigrateOnStartup` | `true` | Apply pending migrations at startup |
| `App:EmergencyNumber` | `999` | Number shown in the interface |
| `App:RequireHttps` | `false` | Enable HTTPS redirection and HSTS |
| `Demo:Enabled` | `false` | Seed fictional data and list the demo accounts on the sign-in page |
| `Demo:Password` | none | Password for the seeded demo accounts |
| `Demo:ResetHours` | `3` | Re-seed demo data after this many hours |
| `RateLimit:AuthPerMinute` | `30` | Sign-in attempts per minute |

Any key can be set as an environment variable using double underscores, for example `ConnectionStrings__Default`.

## Deployment

```
dotnet publish src/EmergencySupport.Web -c Release -o publish
```

Upload the output to any host that runs ASP.NET Core 8 with SQL Server. Copy `appsettings.Production.example.json` to `appsettings.Production.json` beside the app and set the connection string. Migrations run at startup. Point a free uptime monitor at `/health` to keep a sleeping host warm.

## Known limitations

- Updates are polled every 15 seconds. SignalR would make the queue instant.
- The map shows positions only; there is no routing or travel-time estimate.
- Notifications are in-app only, with no SMS or email.
- Responder ranking uses unit match and straight-line distance, not road travel time.
- Priority suggestions come from a small rule set.

## Third-party assets

- [Inter](https://rsms.me/inter/) typeface, SIL Open Font License 1.1 (`wwwroot/fonts/LICENSE-Inter.txt`).
- [Leaflet](https://leafletjs.com/) 1.9.4, BSD 2-Clause (`wwwroot/lib/leaflet/LICENSE`).
- Map tiles from [OpenStreetMap](https://www.openstreetmap.org/copyright) contributors, loaded at runtime under the OpenStreetMap tile usage policy.

## Author

Md. Fahim Karim · fahimkarim.aiub@gmail.com · [@fahimkarim01](https://github.com/fahimkarim01)

## License

MIT. See [LICENSE](LICENSE).
