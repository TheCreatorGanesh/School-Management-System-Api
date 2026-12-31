# School Admission & Faculty Portal (EduAdmin API)

This repository contains a production-grade, highly scalable .NET 10 Web API implementing **Event-Driven Architecture (EDA)** with **Event Sourcing (ES)** and **CQRS (Command Query Responsibility Segregation)**. It serves as the backend engine for the **St. Academic School Management & Enrollment Portal (EduAdmin)**, governing student admissions, faculty onboarding, class scheduling, and real-time staff alerts.

---

## 🏗️ System Architecture Overview

The system explicitly decouples write commands from read queries using the **EventFlow** framework. All state changes are stored as an immutable, append-only log of events rather than overwriting database records.

```mermaid
graph TD
    %% Styling Classes
    classDef api fill:#4a154b,stroke:#fff,stroke-width:1px,color:#fff;
    classDef app fill:#1f6feb,stroke:#fff,stroke-width:1px,color:#fff;
    classDef core fill:#d97706,stroke:#fff,stroke-width:1px,color:#fff;
    classDef infra fill:#059669,stroke:#fff,stroke-width:1px,color:#fff;
    classDef db fill:#374151,stroke:#fff,stroke-width:1px,color:#fff;

    subgraph API [API Presentation Layer]
        Controller[Controllers & DTOs]:::api
    end

    subgraph Application [Application Service Layer]
        Bus[ICommandBus / IQueryProcessor]:::app
        Handlers[Command & Query Handlers]:::app
        ReadModel[PostgreSQL Materialized Read Models]:::app
    end

    subgraph Core [Core Domain Layer]
        Aggregate[Aggregate Roots & Invariants]:::core
        Events[Domain Events]:::core
    end

    subgraph Infrastructure [Infrastructure Layer]
        DI[EventFlow Configuration]:::infra
        DB[(PostgreSQL Store)]:::db
    end

    %% Flow of Writes (Commands)
    Controller -- 1. Dispatch Command --> Bus
    Bus -- 2. Route --> Handlers
    Handlers -- 3. Rehydrate & Invoke --> Aggregate
    Aggregate -- 4. Enforce Invariants & Emit --> Events
    Events -- 5. Append Event Log --> DB
    DB -- 6. Project Events (Async/Sync) --> ReadModel
    ReadModel -- 7. Update Tables --> DB

    %% Flow of Reads (Queries)
    Controller -- Query Read Model --> Bus
    Bus -- Resolve Query --> ReadModel
    ReadModel -- Query Database --> DB
```

### 🌟 Key Architectural Design Principles
* **Event Sourcing (ES):** Aggregate state is rebuilt ("rehydrated") dynamically by retrieving and sequentially replaying past events from the PostgreSQL event store.
* **CQRS:** Writes (Commands) run through pure domain aggregate roots, while Reads (Queries) query highly optimized PostgreSQL read tables updated synchronously by EventFlow projection subscribers.
* **Domain-Driven Design (DDD):** Clean encapsulation of domain logic, value objects, and business invariants without infrastructure leakages.
* **Database Isolation:** Swap the PostgreSQL event log and projections easily by reconfiguring the EventFlow registration module without touching business or API code.

---

## 🛠️ Technology Stack & Dependencies

* **Runtime:** [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
* **CQRS & ES Engine:** [EventFlow (v0.85.5)](https://github.com/eventflow/EventFlow)
* **Event & Read Database:** [PostgreSQL (v12+)](https://www.postgresql.org/) with `EventFlow.PostgreSql`
* **API Documentation & Interactive UI:**
  * [Scalar API Reference](https://scalar.com/) (installed via `Scalar.AspNetCore` with `DeepSpace` theme)
  * Swagger UI (`Swashbuckle.AspNetCore`)
  * OpenAPI Generator (`Microsoft.AspNetCore.OpenApi`)
* **Security & Auth:** JWT Bearer authentication (`Microsoft.AspNetCore.Authentication.JwtBearer`) and custom password hashing.
* **Database Migration Engine:** Embedded SQL script runner integrated into EventFlow's `IPostgreSqlDatabaseMigrator`.

---

## 🏫 Domain Context & Bounded Contexts

The application implements four major domain areas with strict aggregate rules:

### 1. Student Admissions & Enrollment
Exposes endpoints to register children, attach guardians, and progress the application through a strict state machine.
* **Age Guardrail:** Children must be between **3 and 18 years old** to start an application.
* **Guardian Obligation:** An application cannot transition from `Draft` to `Submitted` unless at least one primary guardian contact is attached.
* **Strict State Machine:** `Draft` ──> `Submitted` ──> `UnderReview` ──> `[Approved OR Rejected]`.
* **Immutability Lock:** Once approved or rejected, no further modifications or state transitions are allowed.

```mermaid
stateDiagram-v2
    [*] --> Draft : StartApplication()
    note right of Draft
        Emits: AdmissionApplicationStarted
        Action: AddGuardian()
    end note

    Draft --> Submitted : SubmitApplication()
    note right of Submitted
        Emits: AdmissionApplicationSubmitted
        Invariant: Requires >= 1 primary guardian
    end note

    Submitted --> UnderReview : StartReview(OfficerId)
    note right of UnderReview
        Emits: AdmissionApplicationUnderReview
    end note

    state review_decision <<choice>>
    UnderReview --> review_decision

    review_decision --> Approved : ApproveApplication(Remarks)
    note right of Approved
        Emits: AdmissionApplicationApproved [Terminal]
    end note

    review_decision --> Rejected : RejectApplication(Reason)
    note right of Rejected
        Emits: AdmissionApplicationRejected [Terminal]
    end note
```

### 2. Staff & Faculty Profiles (`StaffAggregate`)
Governs faculty onboarding, profile details, and preference options.
* Automatically generates official sequential employee IDs (e.g., `EDU-2026-XXXX`) and staff usernames (`jsmith_staff`) from raw full names.
* Securely stores dynamic user card details, professional bios, avatars, and notification preferences.

### 3. Class Scheduling & Allocations (`ClassAssignmentAggregate`)
Enables assigned class allocations (room numbers, schedules, student capacities) linked directly to the teaching staff.

### 4. Notifications & Alerts (`NotificationAggregate`)
Allows creating and pushing system messages (e.g. informing an admissions officer when a new application is submitted) and marking them as read.

---

## 📂 Project Directory Structure

```lisptemplate
School-Management-System-Api/
├── api/
│   ├── src/
│   │   ├── SchoolAdmissions.API/             # Controllers, Host configuration, Seeding, Dockerfile
│   │   ├── SchoolAdmissions.Application/     # CQRS Commands, Queries, Handlers, and Read Models
│   │   ├── SchoolAdmissions.Core/            # Aggregates, Domain Events, Exceptions, Value Objects
│   │   └── SchoolAdmissions.Infrastructure/  # EventFlow DI setups, SQL Migrations scripts
│   ├── tests/
│   │   ├── SchoolAdmissions.UnitTests/       # Aggregate Roots and Domain Value Object tests
│   │   └── SchoolAdmissions.IntegrationTests/# End-to-end API integration tests using Fixtures
│   ├── docker/                               # Local docker-compose configuration and environment files
│   ├── infra/                                # Custom database initialization scripts
│   └── docs/                                 # Architectural diagrams and static docs
├── README.md                                 # Root developer guide
└── swagger.yaml                              # OpenAPI 3.0 specification document
```

---

## 📡 API Reference & Endpoints

All routes except `/api/v1/auth/login` and the API documentation pages require a valid HTTP Header `Authorization: Bearer <JWT_TOKEN>`.

| Route | HTTP Verb | Auth | Description | Example Payload / Query |
| :--- | :--- | :---: | :--- | :--- |
| **`/api/v1/auth/login`** | `POST` | ❌ | Authenticate staff and generate JWT | `{ "staffId": "erodriguez_staff", "password": "securePassword123" }` |
| **`/api/v1/auth/logout`** | `POST` | 🛡️ | Log out / Invalidate current session | *None* |
| **`/api/admissions/register`** | `POST` | 🛡️ | Enroll a new student and submit for review | `{ "studentName": "Timothy Jr", "studentDob": "2015-05-10", "studentGrade": "11", "parentName": "Timothy Sr", ... }` |
| **`/api/v1/faculty/onboard`** | `POST` | 🛡️ | Onboard a new teacher and create staff record | `{ "teacherName": "Jane Smith", "teacherEmail": "j.smith@st.edu", "teacherRole": "Faculty", ... }` |
| **`/api/v1/profile`** | `GET` | 🛡️ | Get profile details of logged-in staff | *None* |
| **`/api/v1/profile`** | `PUT` | 🛡️ | Update dynamic staff profile fields | `{ "name": "Dr. Elena Rodriguez", "phone": "#1146" }` |
| **`/api/v1/profile/classes`** | `GET` | 🛡️ | Get assigned classes for the teacher | *None* |
| **`/api/v1/profile/classes/request`** | `POST` | 🛡️ | Request a new class assignment (auto-approved) | `{ "className": "Advanced Calculus", "room": "Room 302", ... }` |
| **`/api/v1/profile/notifications`** | `GET` | 🛡️ | Retrieve alert/notification preferences | *None* |
| **`/api/v1/profile/notifications`** | `PUT` | 🛡️ | Update notification settings | `{ "emailAlerts": true, "systemMessages": false, "weeklySummary": true }` |
| **`/api/v1/search`** | `GET` | 🛡️ | Global query search (students, teachers, classes) | `?q=calculus` |
| **`/api/v1/notifications`** | `GET` | 🛡️ | Get recent system notifications & alerts | *None* |

---

## 🚀 Getting Started

### Prerequisites
* [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for PostgreSQL container)

### Step 1: Clone and Set Up Databases
The project includes a ready-to-use Docker environment inside `api/docker/`. 

To spin up the PostgreSQL container (which initializes with the `school_admissions` schema automatically):

```bash
cd api/docker
# Copy sample env variables
cp .env.example .env

# Start postgres and API containers
docker compose up -d
```

### Step 2: Running Locally
If you want to run the API outside Docker but connect to the Docker PostgreSQL container:

1. Update the database connection string in `api/src/SchoolAdmissions.API/appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "PostgreSQL": "Host=localhost;Database=SchoolManagement;Username=postgres;Password=yoursecurepassword"
     }
   }
   ```
2. Navigate to the API project and start the server:
   ```bash
   cd api/src/SchoolAdmissions.API
   dotnet run
   ```

### Step 3: Configure Firebase Authentication
The API utilizes Firebase Authentication for identity validation. 

1. **Local Development (Offline Mode)**: By default, `BypassSignatureValidation` is set to `true` in `appsettings.Development.json`. This allows running offline and using mock tokens (e.g. `mock-token-erodriguez_staff@academic-high.edu`) to simulate logins.
2. **Production/Staging Configuration**:
   * Set your real Firebase `ProjectId`.
   * **Set `BypassSignatureValidation` to `false`** to enforce cryptographic signature checks against Google's public OIDC endpoints.
   ```json
   "Firebase": {
     "ProjectId": "your-firebase-project-id",
     "BypassSignatureValidation": false
   }
   ```

### Step 4: Explore Interactive Documentation
When running in `Development` mode, you can access the following API interactive environments:
* **Scalar API Reference (Recommended):** `http://localhost:8080/scalar/v1` (with sleek dark-themed interactive playground)
* **Swagger UI:** `http://localhost:8080/swagger`
* **Raw OpenAPI Specification:** `http://localhost:8080/openapi/v1.json`

---

## 🧪 Seeding & Default Credentials

When the PostgreSQL database is migrated and empty, the API automatically seeds default data via `SeedingService.cs` so you can test immediately:

* **Staff ID / Username:** `erodriguez_staff`
* **Default Password:** `securePassword123`
* **Assigned Class:** *Advanced Calculus (Room 302, Daily, 08:30 AM)*
* **Sample Notification:** *Timothy Vance registration submission request alert*

---

## 🔬 Executing Tests

The solution contains a comprehensive test coverage layout.

### 1. Unit Tests (`SchoolAdmissions.UnitTests`)
Verify pure business invariants on aggregates and domain objects in isolation (no databases needed).

```bash
dotnet test api/tests/SchoolAdmissions.UnitTests/SchoolAdmissions.UnitTests.csproj
```

### 2. Integration Tests (`SchoolAdmissions.IntegrationTests`)
Run end-to-end scenarios, verifying JWT generation, database migration scripts, API controllers routing, EventFlow dispatch pipelines, and read model synchronization.

```bash
dotnet test api/tests/SchoolAdmissions.IntegrationTests/SchoolAdmissions.IntegrationTests.csproj
```

---

## 📝 Database Migration Guide

Database migrations are defined as SQL scripts under the `api/src/SchoolAdmissions.Infrastructure/Migrations/Scripts` folder as embedded resources.

To add a new database table or modify existing columns:
1. Create a new `.sql` file inside `api/src/SchoolAdmissions.Infrastructure/Migrations/Scripts/` (e.g. `004_AddNewTable.sql`).
2. Set the file's build action to **Embedded Resource**.
3. On application startup, `DatabaseMigratorService` will automatically detect the new resource, apply the DDL/DML, and mark it as executed.

---

## 📄 License

This project is licensed under the [Proprietary License - All Rights Reserved](LICENSE).

---

## 🧹 Pre-Commit Secret Scanning

This repository uses [Husky.Net](https://alirezanet.github.io/Husky.Net/) and [Gitleaks](https://github.com/gitleaks/gitleaks) to scan staged changes and block commits containing secrets.

1. Install Gitleaks (required for pre-commit secret scanning):

   ```bash
   brew install gitleaks
   ```

2. Install the local .NET tools and Git hooks:

   ```bash
   dotnet tool restore && dotnet husky install
   ```
