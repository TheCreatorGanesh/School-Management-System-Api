# School Admissions System Architecture & Flow Diagrams

This document contains flow diagrams mapping out the architecture, request pipelines, and state transitions of the school admissions system.

---

## 1. CQRS and Event Sourcing Request/Response Pipeline

This diagram shows how a write operation (Command) and a read operation (Query) flow through the different layers of the architecture (API, Application, Core, and Infrastructure) using **EventFlow**.

```mermaid
graph TD
    %% Styling Classes
    classDef api fill:#4a154b,stroke:#fff,stroke-width:1px,color:#fff;
    classDef app fill:#1f6feb,stroke:#fff,stroke-width:1px,color:#fff;
    classDef core fill:#d97706,stroke:#fff,stroke-width:1px,color:#fff;
    classDef infra fill:#059669,stroke:#fff,stroke-width:1px,color:#fff;
    classDef db fill:#374151,stroke:#fff,stroke-width:1px,color:#fff;

    subgraph API [API Layer]
        Controller[AdmissionsController]:::api
    end

    subgraph Application [Application Layer]
        Bus[ICommandBus / IQueryProcessor]:::app
        Handlers[Command/Query Handlers]:::app
        ReadModel[AdmissionReadModel]:::app
    end

    subgraph Core [Core Domain Layer]
        Aggregate[AdmissionAggregateRoot]:::core
        Events[Domain Events]:::core
    end

    subgraph Infrastructure [Infrastructure Layer]
        EF[EventFlow Config]:::infra
        DB[(PostgreSQL Store)]:::db
    end

    %% Flow of Writes (Commands)
    Controller -- 1. Dispatch Command --> Bus
    Bus -- 2. Route --> Handlers
    Handlers -- 3. Load & Invoke --> Aggregate
    Aggregate -- 4. Enforce Invariants & Emit --> Events
    Events -- 5. Save Events --> DB
    DB -- 6. Project Events Async/Sync --> ReadModel
    ReadModel -- 7. Update Table --> DB

    %% Flow of Reads (Queries)
    Controller -- Query Read Model --> Bus
    Bus -- Resolve Query --> ReadModel
    ReadModel -- Query Database --> DB
```

---

## 2. Admission Application Lifecycle & State Transitions

The core domain aggregate (`AdmissionAggregate`) enforces the strict state-machine transitions of the application lifecycle:

```mermaid
stateDiagram-v2
    [*] --> Draft : StartApplication()
    note right of Draft
        Emits: AdmissionApplicationStarted
        Attributes: KidDetails, AcademicYear
        Action: AddGuardian() [Multiple allowed]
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
        Emits: AdmissionApplicationApproved
        Terminal State
    end note

    review_decision --> Rejected : RejectApplication(RejectionReason)
    note right of Rejected
        Emits: AdmissionApplicationRejected
        Terminal State
    end note
```

---

## Key Components Reference

1. **API Controllers (`AdmissionsController`)**:
   Receives HTTP requests (`POST /api/admissions/start`, `submit`, `review`, etc.), maps them to application commands, dispatches them via the `ICommandBus`, and handles domain exceptions returning appropriate status codes.

2. **Application Commands & Handlers (`AdmissionCommands` / `AdmissionCommandHandlers`)**:
   Encapsulates user intent and delegates invocation directly to the `AdmissionAggregate`.

3. **Core Domain Aggregate (`AdmissionAggregate`)**:
   The single source of truth containing business rules and invariant checks (e.g., student age verification, guardian requirements). It generates domain events and applies them to rebuild state dynamically (rehydration).

4. **Read Models (`AdmissionReadModel`)**:
   Subscribe to domain events (`AdmissionApplicationStarted`, `GuardianDetailsAdded`, etc.) to build a flattened SQL projection inside the `admission` database table for efficient querying.
