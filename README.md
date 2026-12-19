# Emergency Support System · জরুরি সহায়তা

![CI](https://github.com/fahimkarim01/emergency-support-system/actions/workflows/ci.yml/badge.svg)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4)
![React 19](https://img.shields.io/badge/React-19-149eca)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

A bilingual (Bangla and English) emergency help platform for Bangladesh. Someone in trouble sends a request in two taps. A control-room operator checks it and offers it to the nearest free responder. The person follows each step live on their phone.

Live site: https://emergency-support-system.runasp.net (the "See it from every side" buttons open a 30-minute session as a citizen, responder or operator).

This is an independent project and not an official service. In danger to life, call 999 first.

## Features

| Role | What it covers |
|---|---|
| Citizen | Three-step report (what, where, details) with GPS or a division and district picker. A tracking page with a map, distance and arrival estimate, timeline, cancel and rating. All national emergency numbers one tap away. |
| Responder | A phone-first job card: accept or decline, then big buttons for set off, arrived and finished, optional live location sharing |
| Operator | Prioritised queue with response timers, live map, responders ranked by unit match and distance, a command palette (Ctrl K). |
| Administrator | Response-time and rating charts, user management, an activity log |

Bangla is the default language, with an English switch. Digits and times follow Bangladesh conventions (Bangla numerals, Asia/Dhaka). Updates are pushed over SignalR, so lists, counters and map markers move without a refresh.

## Emergency numbers in the app

999 National Emergency Service · 102 Fire Service and Civil Defence · 109 violence against women and children · 1098 child helpline · 16263 health call centre · 333 national information service · 1090 weather and disaster warning.

## Tech stack

| Layer | Choice |
|---|---|
| Server | .NET 8, ASP.NET Core, a JSON API under `/api/v1`, SignalR for live updates |
| Data | Entity Framework Core 8, SQL Server (SQLite in automated tests) |
| Identity | ASP.NET Core Identity, integer keys, four roles |
| Client | React 19, TypeScript, Vite, Tailwind CSS 4, Radix UI primitives, Motion, TanStack Query, React Router, i18next, Recharts, Leaflet |
| Fonts | Inter and Noto Sans Bengali, self-hosted through Fontsource |
| Maps | OpenStreetMap tiles |
| Tests | xUnit with `WebApplicationFactory` end-to-end tests |
| CI | GitHub Actions: client build, `npm audit`, .NET build and test, vulnerable package check |

## Architecture

```mermaid
flowchart LR
    Browser["React app<br/>(served by ASP.NET)"] -->|JSON + cookie| Api
    Browser <-->|SignalR| Hub
    subgraph Web["EmergencySupport.Web"]
        Api["API controllers<br/>/api/v1"] --> Svc["Services<br/>incident, dispatch,<br/>responder, admin"]
        Hub["LiveHub"]
        Act["Activity service"]
    end
    Act --> Data
    Svc --> Data["EmergencySupport.Data<br/>EF Core, migrations, seed"]
    Data --> DB[("SQL Server")]
    Svc --> Core["EmergencySupport.Core<br/>state machine, rules"]
```

`Core` holds the incident state machine and has no framework dependency. `Data` owns the model, constraints, migrations and sample data. `Web` holds the services, the API and the built client in `wwwroot`. The client source lives in `src/EmergencySupport.Web/ClientApp`.

## Incident lifecycle

```mermaid
stateDiagram-v2
    [*] --> Submitted
    Submitted --> Triaged: operator checks
    Triaged --> Dispatched: responder accepts
    Dispatched --> EnRoute
    EnRoute --> OnScene
    OnScene --> Resolved
    Resolved --> Closed
    Submitted --> Rejected
    Triaged --> Rejected
    Submitted --> Cancelled
    Triaged --> Cancelled
```

One class writes status, and it checks every move against the state machine. The database backs the rules with filtered unique indexes (one active job per responder and per incident), row versions for concurrent edits, and a check constraint on ratings.

## Sample data

With `Demo:Enabled` on, the app creates about 65 sample people (administrators, operators, responders across eight divisions, citizens) with Bangladeshi names and no password, so none of them can be signed in to directly. A background service then keeps the data current. It fills about two months of history on first run. After that it adds new requests every minute or so, moves them through the lifecycle, updates responder positions and prunes old rows. All timestamps are relative to the current time, so nothing needs a manual reset.

Demo sessions are signed in on the server, last 30 minutes and only see data that belongs to sample accounts. Requests from real registered users are never shown to demo staff.

## Security

- Cookie sign-in with lockout after five failures, a timing-equalised login for unknown emails, and rate limits on sign-in and reporting.
- An anti-forgery token on every non-GET call and per-record access checks (a citizen gets a 404 for someone else's request).
- A strict Content Security Policy with no inline scripts.
- Dependencies checked in CI with `npm audit` and `dotnet list package --vulnerable`.

## Getting started

Requirements: .NET 8 SDK, Node 22, SQL Server (or LocalDB).

```bash
cd src/EmergencySupport.Web/ClientApp
npm ci
npm run build

cd ..
dotnet run
```

The first run applies migrations. Set `Demo:Enabled` to `true` in `appsettings.Development.json` to create the sample data. During client work, run `npm run dev` in `ClientApp`; Vite proxies `/api` and `/hubs` to `http://localhost:5080`.

```bash
dotnet test
```

## Configuration

| Setting | Meaning |
|---|---|
| `ConnectionStrings:Default` | SQL Server connection string |
| `Demo:Enabled` | Create sample data, keep it current and enable the demo buttons |
| `Admin:Email`, `Admin:Password` | First administrator, created on startup when set |
| `App:RequireHttps` | Redirect to HTTPS and send HSTS |
| `RateLimit:AuthPerMinute` | Sign-in attempts per minute per address |

Production secrets belong in `appsettings.Production.json` (git-ignored) or environment variables.

## Deployment

`dotnet publish -c Release` builds the client first (it runs `npm ci` and `npm run build`) and writes a folder that any IIS host can serve.

## Known limitations

- Locations go down to district level plus a free-text area. A full upazila and union list is not included.
- Notification text written by the system is English on the server and translated in the browser by pattern, so unusual wording can stay in English.
- Live updates use one broadcast signal, and each client then refetches only what it is allowed to see.

## Credits

Inter and Noto Sans Bengali (SIL Open Font License), Leaflet, OpenStreetMap contributors, Radix UI, Motion, Recharts, Lucide icons.

## Author

Md. Fahim Karim · fahimkarim.aiub@gmail.com · [@fahimkarim01](https://github.com/fahimkarim01)

## License

MIT. See [LICENSE](LICENSE).
