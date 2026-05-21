# School Admission System - Event-Driven & Event-Sourced Architecture

This repository contains a production-grade .NET Web API implementing a highly scalable **Event-Driven Architecture (EDA)** with **Event Sourcing (ES)** and **CQRS (Command Query Responsibility Segregation)**. The business domain models the sequential process of **Enrolling and Admitting Students** into a school while strictly enforcing core business invariants.

---

## 🏗️ Architectural Core Concepts

Unlike traditional CRUD systems that store only the *current state* of an object by overwriting rows, this system relies on **Event Sourcing** where every lifecycle change is permanently recorded as an immutable event. 

* **Event Sourcing (ES):** The system's state is fully derived and "rehydrated" in memory by sequentially replaying historical events.
* **CQRS:** Explicitly separates mutation operations (**Commands**) from retrieval operations (**Queries**). The write pipeline and read-optimized views scale independently.
* **Domain-Driven Design (DDD):** Domain rules and integrity guardrails are encapsulated safely within the `AdmissionApplication` Aggregate Root.
* **Eventual Consistency:** Instead of heavy, immediate relational database locks, the write path updates asynchronously via a subscriber network to deliver fast user experiences.

---

## 🛠️ Technical Stack & Infrastructure

The application leverages high-performance enterprise abstractions and patterns:

* **ASP.NET Core (Web API):** Serves as the web interface exposing HTTP endpoints to process user intents into structured Command objects.
* **EventFlow Framework:** An opinionated .NET framework that manages the plumbing for CQRS commands, aggregate root behaviors, event upcasting, and database mapping.
* **PostgreSQL Persistence:** Configured as our immutable event log database. EventFlow automatically maps events into JSON blobs mapped to incrementing sequential version sequences (`AggregateSequenceNumber`).
* **Ecosystem Extensibility:** The decoupled architecture allows swapping the underlying storage to native engines like **EventStoreDB (Kurrent)** and routing events out-of-process via **Apache Kafka** distributed streams without modifying the core business code.

---

## 🏫 Domain Context & Business Rules

The system enforces deterministic state transitions for the `AdmissionApplication` aggregate root using the following strict business boundaries:

### 🛡️ Business Invariants (Enforced Logic)
1. **Age Guardrail:** A child must be between 3 and 18 years old to begin an application.
2. **Guardian Obligation:** An application cannot transition to a "Submitted" state without at least one primary guardian contact attached.
3. **Sequential State Machine:** The application status must move strictly in order: `Draft` ──> `Submitted` ──> `UnderReview` ──> `[Approved OR Rejected]`.
4. **Immutability Lock:** Once an application enters an `Approved` or `Rejected` terminal state, no further modifications or state changes are permitted.

### 📋 Chronological Domain Events
Every state mutation emits a corresponding explicit event, forming the historical audit stream:
* `AdmissionApplicationStarted`
* `GuardianDetailsAdded`
* `AdmissionApplicationSubmitted`
* `AdmissionApplicationApproved`
* `AdmissionApplicationRejected`

---

## 🔄 Technical Workflow Blueprint

When an admission action takes place, data flows through the application according to these isolated boundaries:

[ HTTP POST ] ──> Command Input ──> Rehydrate Aggregate ──> Check Invariants
│                      │
(Replay Past Events)    (Emit New Event)
│                      │
[ Read Dashboard ] <── Async Projection <── Dispatch Event <── Append to DB Log

1. **Command Input:** The API captures intent (e.g., `SubmitAdmissionCommand`) alongside its payload parameters.
2. **Rehydration:** The repository retrieves the stream of historical events associated with the specific `AdmissionApplicationId` from the PostgreSQL event table and replays them chronologically to restore the exact state in memory.
3. **Invariant Check:** The core domain logic evaluates the request against current state constraints. If valid, the aggregate generates a new event (`AdmissionApplicationSubmitted`).
4. **Persistence:** The new event is safely appended to the database log. EventFlow handles the sequence version verification to proactively avoid concurrency collisions.
5. **Dispatch:** The system pushes the event out to the internal or distributed Pub/Sub message broker pipeline.
6. **Eventual Consistency:** Specialized projection handlers capture the dispatched events asynchronously, flattening the data into a read-optimized materialized view context (`AdmissionApplicationDetailsView`) for instant UI retrieval.

---

## 🚀 Getting Started

### Prerequisites
* .NET 8.0 SDK or .NET 9.0 SDK
* PostgreSQL Instance (v12 or higher)

### Packages Configuration
The solution depends on the following core EventFlow packages:
```bash
dotnet add package EventFlow
dotnet add package EventFlow.PostgreSql
dotnet add package EventFlow.AspNetCore

Configuration
Update your database connection string in appsettings.json or Program.cs to map your PostgreSQL instance:

{
  "ConnectionStrings": {
    "PostgreSQL": "Host=localhost;Database=SchoolAdmissionDb;Username=postgres;Password=yoursecurepassword"
  }
}

📝 License
This project is licensed under the MIT License.
