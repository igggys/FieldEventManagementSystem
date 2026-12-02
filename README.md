# Field Event Management System

A system that manages field events in real time. An event comes in from an external source and goes through an **Agent** to a central **Backend**. The Backend stores it in **SQL Server**, and the dispatcher is notified immediately: over SignalR while the browser is open, and by e-mail when it is closed.

Stack: **.NET 10**, ASP.NET Core, EF Core, NServiceBus (SQL Server transport), SignalR, **Angular 20**, SQL Server.

---

## Repository layout

| Folder | Purpose |
|---|---|
| `FieldEventManagementSystem.WebAgent` | Agent host (ASP.NET Core + NServiceBus endpoint `WebAgent`) |
| `FieldEventManagementSystem.WebAgent.ApplicationModel` | Agent controllers, DI, health checks, NServiceBus configuration |
| `FieldEventManagementSystem.WebAgent.ServiceModel` | Agent contracts: requests, commands, `IAddressGeocoder` |
| `FieldEventManagementSystem.WebAgent.ServiceModel.Implementation` | `NewEventSaga` and handlers: geocoding, persist, submit to Backend, notify dispatchers |
| `FieldEventManagementSystem.BackendApplication` | Backend host (REST API, SignalR hub `/hubs/presence`) |
| `FieldEventManagementSystem.BackendApplication.ApplicationModel` | Controllers, JWT/API-key authentication, `EventDeskService`, presence, panels |
| `FieldEventManagementSystem.BackendApplication.ServiceModel` | Backend DTOs, `Hasher` |
| `FieldEventManagementSystem.DomainModel` | Entities and enums (`EventStatus`, `EventPriority`, `EmployeeType` …) |
| `FieldEventManagementSystem.DomainModel.Implementation` | `EventTransitions`, the event state machine |
| `FieldEventManagementSystem.DataManagement.EntityModel(.Implementation)` | EF Core `DbContext`, table configurations, `Repository` |
| `FieldEventManagementSystem.Notification.Mail` | E-mail sending through the NServiceBus queue (MailKit) with retries |
| `FieldEventManagementSystem.Options` | Typed configuration options |
| `FieldEventManagementSystem.Front` | Angular client (Manager / Field Operator screens) |
| `*.Tests` | xUnit tests (state machine, saga, handlers, services, controllers) |
| `docs/` | Architecture documents and screenshots |

---

## Prerequisites

- **.NET SDK 10**
- **Node.js 20+** and npm (Angular CLI is installed locally from `package.json`)
- **SQL Server** (Express or higher; LocalDB also works) reachable with the connection strings below
- Visual Studio 2022 17.14+ / Rider (optional; the solution file is `FieldEventManagementSystem.slnx`)
- A trusted ASP.NET Core development certificate: `dotnet dev-certs https --trust`

The NServiceBus license file is `FieldEventManagementSystem.WebAgent/License.xml`. The Backend project links the same file, so nothing else is needed.

---

## Configuration

Both services read `appsettings.json`, with `appsettings.Development.json` layered on top. **Do not commit real passwords.** Put local values into User Secrets or environment variables instead, for example:

```bash
cd FieldEventManagementSystem.BackendApplication
dotnet user-secrets set "SqlConnection:ConnectionString" "Server=.\SQLEXPRESS;Database=FieldEventManagementSystemDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

Environment variables use `__` as the separator, e.g. `SqlConnection__ConnectionString`.

### Backend (`FieldEventManagementSystem.BackendApplication`)

| Key | Meaning |
|---|---|
| `Hosting:Mode` | `Test` (Swagger enabled) or `Production` |
| `SqlConnection:ConnectionString` | Business database (tables are created automatically) |
| `ServiceBus:EndpointName` | `BackendApplication` |
| `ServiceBus:ConnectionString` | NServiceBus transport/persistence database (created automatically if missing) |
| `Authentication:SigningKey` | JWT signing key, **at least 32 characters** |
| `Authentication:Issuer` / `Audience` / `TokenLifetimeMinutes` | JWT parameters |
| `WebAgent:ApiKey` | Key that the Agent must send in the `X-Api-Key` header |
| `Cors:Origins` | Allowed client origins (default `http://localhost:4200`) |
| `Mail:Host` / `Port` / `EnableSsl` / `UserName` / `Password` / `FromName` | SMTP. If these are left empty, mail is **disabled** with a warning in the log and the system still runs |

### WebAgent (`FieldEventManagementSystem.WebAgent`)

| Key | Meaning |
|---|---|
| `Hosting:Mode` | `Test` / `Production` |
| `SqlConnection:ConnectionString` | Same business database as the Backend |
| `ServiceBus:EndpointName` | `WebAgent` |
| `ServiceBus:ConnectionString` | Transport database (can be the same as the Backend's) |
| `ServiceBus:ImmediateRetries` / `DelayedRetries` / `DelayedRetrySeconds` | Retry policy for messages, including delivery to the Backend |
| `Backend:BaseAddress` | Backend URL, default `https://localhost:44387/` |
| `Backend:ApiKey` | Must equal `WebAgent:ApiKey` of the Backend |
| `Nominatim:BaseAddress` / `UserAgent` | Geocoding service (OpenStreetMap) used when an event comes with an address and no coordinates |
| `Mail:*` | SMTP for dispatcher notifications (optional, as above) |

### Angular client

`FieldEventManagementSystem.Front/src/environments/environment.development.ts` → `apiUrl` must point to the Backend (default `https://localhost:44387`).

---

## Running locally

Start the components **in this order**: Backend → WebAgent → Front.

### 1. Backend

In Visual Studio, select the **IIS Express** profile. It listens on `https://localhost:44387`, which is the address the Agent and the client expect by default.

From the command line:

```bash
dotnet run --project FieldEventManagementSystem.BackendApplication --launch-profile https
```

The `https` profile listens on `https://localhost:7285`. In that case, change `Backend:BaseAddress` (WebAgent) and `apiUrl` (Front) to match.

On first start the Backend:
- creates the business tables and the NServiceBus tables;
- seeds the demo users and the event sources (see below);
- resets all employees to *Offline*.

### 2. WebAgent

Visual Studio: profile **IIS Express** (`https://localhost:44352`). CLI:

```bash
dotnet run --project FieldEventManagementSystem.WebAgent --launch-profile https   # https://localhost:7175
```

### 3. Front

```bash
cd FieldEventManagementSystem.Front
npm install
npm start          # http://localhost:4200
```

Visual Studio can start all three together through a multiple startup projects configuration.

---

## Demo data

| Role | Login (Email) | Password |
|---|---|---|
| Manager / dispatcher | `dispatcher.EventManagement@gmail.com` | `1` |
| Field operator | `2` | `2` |

New employees can be created from the Manager screen.

Registered event sources:

| SourceId | Name |
|---|---|
| `DCBE6324-F278-4623-A23F-A8C90E84697F` | אינטרנט (Web) |
| `2C7FBDE9-EAB8-44F4-B496-BA4F7865E7C6` | אחר (Other) |

To connect a new source, add a row to the `EventSources` table. No code change is needed.

---

## Running the E2E flow

1. Open the client at `http://localhost:4200` and log in as the **dispatcher**.
2. Send an event to the Agent through Swagger (`https://localhost:44352/swagger`, Test mode only) or with curl:

   ```bash
   curl -k -X POST https://localhost:44352/api/Events/NewEvent \
     -H "Content-Type: application/json" \
     -d '{
           "sourceId": "DCBE6324-F278-4623-A23F-A8C90E84697F",
           "signalDescription": "Water leak in the main hall",
           "signalAddress": "Herzl 1, Haifa"
         }'
   ```

   Instead of `signalAddress` you can send `"signalCoordinates": { "x": 34.98, "y": 32.82 }` (x = longitude, y = latitude).
3. The Agent answers `200 OK` immediately. `NewEventSaga` then runs these steps:
   - geocodes the address if no coordinates were sent;
   - saves the event;
   - sends it to the Backend (`POST /api/EventsReader/NewEvent` with `X-Api-Key`);
   - queues an e-mail to every active dispatcher.
4. The new event appears on the dispatcher screen **without a page refresh** (SignalR `DeskChanged`). If mail is configured, the dispatcher also gets an e-mail.

If the Backend is down at step 3, the message stays in the SQL Server queue and is retried. The event is not lost: it is already saved in the database, and the dispatcher e-mail does not depend on the Backend.

---

## Tests

```bash
dotnet test FieldEventManagementSystem.slnx
```

| Project | Covers |
|---|---|
| `FieldEventManagementSystem.DomainModel.Tests` | `EventTransitions`: allowed and forbidden status transitions, terminal states |
| `FieldEventManagementSystem.WebAgent.Tests` | `NewEventSaga`, handlers (geocode / persist / submit / notify), controller validation, mail, hosting |
| `FieldEventManagementSystem.BackendApplication.Tests` | `EventDeskService`, authentication, employees, panels (EF Core InMemory) |

Front-end unit tests: `cd FieldEventManagementSystem.Front && npm test`.

---

## Useful endpoints

| Service | URL |
|---|---|
| Backend Swagger (Test mode) | `https://localhost:44387/swagger` |
| WebAgent Swagger (Test mode) | `https://localhost:44352/swagger` |
| Health JSON | `/health` on each service |
| Health dashboard | `/health-ui` on each service |
| Logs | `logs/backend-*.log`, `logs/webagent-*.log` in each service's working folder |

---

## Documentation

Architecture descriptions (components, Agent, state machine, data model, security, failure behaviour, trade-offs) are in [`docs/`](docs/).
