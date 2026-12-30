# School Admissions API — Comprehensive Technical Reference

**Version:** 1.0.0  
**Framework:** .NET 10 + EventFlow 0.85.5 + PostgreSQL  
**Architecture:** Event-Sourced CQRS  
**Base URL (dev):** `http://localhost:8080`

---

## Table of Contents

1. [Executive Summary](#1-executive-summary)
2. [Architecture Overview](#2-architecture-overview)
3. [Design Decisions](#3-design-decisions)
4. [Authentication & Security Model](#4-authentication--security-model)
5. [API Endpoints](#5-api-endpoints)
   - 5.1 [Authentication](#51-authentication--apiv1auth)
   - 5.2 [Admissions](#52-admissions--apiadmissions)
   - 5.3 [Students](#53-students--apiv1students)
   - 5.4 [Faculty](#54-faculty--apiv1faculty)
   - 5.5 [Profile](#55-profile--apiv1profile)
   - 5.6 [Notifications](#56-notifications--apiv1notifications)
   - 5.7 [Search](#57-search--apiv1search)
   - 5.8 [Health](#58-infrastructure--health)
6. [Data Models](#6-data-models)
7. [Domain Model & Event Sourcing](#7-domain-model--event-sourcing)
8. [Error Handling](#8-error-handling)
9. [Configuration Reference](#9-configuration-reference)
10. [Deployment Architecture](#10-deployment-architecture)
11. [Appendix: ID Formats & Conventions](#11-appendix-id-formats--conventions)

---

## 1. Executive Summary

The **School Admissions API** is a backend service that manages school enrollment, faculty operations, and administrative tasks for a K–12 institution. It implements **Event Sourcing** and **CQRS** (Command Query Responsibility Segregation) using the EventFlow library on top of .NET 10 and PostgreSQL.

All **writes** (commands) produce immutable, append-only domain events stored in a PostgreSQL event log. **Reads** (queries) are served from denormalized projection tables (read models) updated as events are applied. This architecture ensures:

- **Full audit trail** — every state change is traceable
- **Temporal queries** — system state can be replayed to any point in time
- **Decoupled reads/writes** — query performance is independent of write complexity

**Who should read this document:**

| Audience | Relevant Sections |
|---|---|
| Frontend / API Consumer | 4, 5, 6, 8 |
| Backend Developer | 2, 3, 4, 5, 6, 7, 8 |
| DevOps / SRE | 9, 10 |
| Architect / Tech Lead | 2, 3, 7, 10 |

---

## 2. Architecture Overview

### 2.1 Layer Diagram

```
┌──────────────────────────────────────────────────────┐
│                   HTTP Clients                        │
│          (Browser, Angular UI, Mobile App)            │
└────────────────────┬─────────────────────────────────┘
                     │ HTTP/HTTPS
┌────────────────────▼─────────────────────────────────┐
│               API Layer (.NET 10)                     │
│   Auth, Admissions, Students, Faculty, Profile,       │
│   Notifications, Search controllers                   │
│   ○ Zero business logic                               │
│   ○ Deserializes requests → Commands/Queries          │
│   ○ Translates domain exceptions → HTTP codes         │
└──────────┬───────────────────────┬───────────────────┘
           │ ICommandBus           │ IQueryProcessor
┌──────────▼────────┐   ┌──────────▼────────────────┐
│ Command Handlers  │   │   Query Handlers           │
│   (write side)    │   │   (read side)              │
└──────────┬────────┘   └──────────┬────────────────┘
           │ Aggregate methods     │ Read model queries
┌──────────▼────────┐   ┌──────────▼────────────────┐
│ Core Domain Layer │   │  Read Models (Projections) │
│ AdmissionAggregate│   │  (SQL projection tables)   │
│ StaffAggregate    │   └───────────────────────────┘
│ ClassAssignment   │
│ NotificationAgg.  │
└──────────┬────────┘
           │ Domain Events (append-only)
┌──────────▼──────────────────────────────────────────┐
│            Infrastructure Layer                      │
│  EventFlow PostgreSQL Event Store                    │
│  DatabaseMigratorService + SeedingService            │
└─────────────────────────────────────────────────────┘
```

### 2.2 Request Pipeline — Write Path (Command)

```
  HTTP Client        Controller       ICommandBus     CommandHandler     Aggregate        PostgreSQL
      │                  │                │                │                │                │
      │  POST /api/      │                │                │                │                │
      │  admissions/     │                │                │                │                │
      │  register        │                │                │                │                │
      ├─────────────────►│                │                │                │                │
      │                  │  PublishAsync   │                │                │                │
      │                  │  (StartAdmis-  │                │                │                │
      │                  │  sionCommand)  │                │                │                │
      │                  ├───────────────►│                │                │                │
      │                  │                │  Handle        │                │                │
      │                  │                │  (command)     │                │                │
      │                  │                ├───────────────►│                │                │
      │                  │                │                │  Load aggregate│                │
      │                  │                │                │  by ID (replay │                │
      │                  │                │                │  events)       │                │
      │                  │                │                ├───────────────►│                │
      │                  │                │                │                │  Rehydrate     │
      │                  │                │                │                │  from event log│
      │                  │                │                │                │◄───────────────┤
      │                  │                │                │                │                │
      │                  │                │                │  ┌─────────────┤                │
      │                  │                │                │  │ Enforce     │                │
      │                  │                │                │  │ business    │                │
      │                  │                │                │  │ invariants  │                │
      │                  │                │                │  ├─────────────┘                │
      │                  │                │                │                │                │
      │                  │                │                │  ┌─────────────┤                │
      │                  │                │                │  │ Emit(Admis- │                │
      │                  │                │                │  │ sionApplica-│                │
      │                  │                │                │  │ tionStarted)│                │
      │                  │                │                │  ├─────────────┘                │
      │                  │                │                │                │                │
      │                  │                │                │  Append new    │                │
      │                  │                │                │  event to      │                │
      │                  │                │                │  event store   │                │
      │                  │                │                ├───────────────►│                │
      │                  │                │                │                ├───────────────►│
      │                  │                │                │                │                │
      │                  │                │  Commit        │                │                │
      │                  │                │  confirmed     │                │                │
      │                  │                │◄───────────────┤                │◄───────────────┤
      │                  │                │                │                │                │
      │                  │  IExecution    │                │                │                │
      │                  │  Result        │                │                │                │
      │                  │◄───────────────┤                │                │                │
      │                  │                │                │                │                │
      │                  │                │     ┌──────────────────────────────────────────┐ │
      │                  │                │     │ Read model projector updates projection  │ │
      │                  │                │     │ table asynchronously                     │ │
      │                  │                │     └──────────────────────────────────────────┘ │
      │  201 Created     │                │                │                │                │
      │◄─────────────────┤                │                │                │                │
      │                  │                │                │                │                │
```

### 2.3 Request Pipeline — Read Path (Query)

```
  HTTP Client        Controller       IQueryProcessor    QueryHandler      PostgreSQL
      │                  │                │                  │                │
      │  GET /api/v1/    │                │                  │                │
      │  students        │                │                  │                │
      ├─────────────────►│                │                  │                │
      │                  │  ProcessAsync   │                  │                │
      │                  │  (GetStudents- │                  │                │
      │                  │  Query)        │                  │                │
      │                  ├───────────────►│                  │                │
      │                  │                │  Handle(query)   │                │
      │                  │                ├─────────────────►│                │
      │                  │                │                  │  SELECT from   │
      │                  │                │                  │  projection    │
      │                  │                │                  │  table         │
      │                  │                │                  ├───────────────►│
      │                  │                │                  │                │
      │                  │                │                  │  Rows          │
      │                  │                │                  │◄───────────────┤
      │                  │                │                  │                │
      │                  │                │  StudentRegistry │                │
      │                  │                │  Response        │                │
      │                  │                │◄─────────────────┤                │
      │                  │                │                  │                │
      │                  │◄───────────────┤                  │                │
      │                  │                │                  │                │
      │  200 OK + JSON   │                │                  │                │
      │◄─────────────────┤                │                  │                │
      │                  │                │                  │                │
```

---

## 3. Design Decisions

### 3.1 Why Event Sourcing?

Traditional CRUD systems destroy historical state on every update. The school admissions domain has inherent requirements for auditability: *Who approved this application? When was it submitted? What guardian information was on file at the time of submission?* Event Sourcing answers all of these questions naturally — each domain event is an immutable fact recorded forever.

**Trade-off acknowledged:** Event Sourcing adds complexity. Queries require a separate read model; migrations must be non-destructive. This overhead is worthwhile for an admissions system where regulatory and audit requirements are paramount.

### 3.2 Why CQRS?

Controllers contain **zero business logic**. Every write operation dispatches a command to an aggregate via `ICommandBus`; every read operation queries a flat projection via `IQueryProcessor`. This separation enables:

- Independent scaling of read and write workloads
- Read models optimized for specific UI query shapes
- Strict enforcement that all invariants live in domain aggregates only

### 3.3 Why EventFlow?

EventFlow is a mature .NET library providing Event Sourcing + CQRS infrastructure without heavy framework opinions. It integrates cleanly with `Microsoft.DependencyInjection` via the `AddSchoolAdmissionsEventFlow()` extension.

### 3.4 Why PostgreSQL for the Event Store?

PostgreSQL's `JSONB` columns and transactional guarantees make it an excellent event store. The EventFlow PostgreSQL adapter provides atomic event appending (optimistic concurrency), efficient replay by aggregate ID, and familiar operational tooling.

### 3.5 Firebase for Password Management

Authentication uses two layers: the API issues **JWT tokens** for session management, while **Firebase Authentication** acts as the identity provider for password storage and verification. A `BypassSignatureValidation` flag in `appsettings.json` allows development/testing without a live Firebase project.

---

## 4. Authentication & Security Model

### 4.1 Overview

All endpoints (unless marked `[AllowAnonymous]`) require a valid **JWT Bearer token**:

```
Authorization: Bearer <JWT_TOKEN>
```

### 4.2 JWT Token Details

| Property | Value |
|---|---|
| Algorithm | HMAC-SHA256 (`HS256`) |
| Issuer | `Jwt:Issuer` config (e.g., `http://localhost:8080`) |
| Audience | `Jwt:Audience` config (e.g., `http://localhost:4200`) |
| Expiry (standard) | **1 hour** from issuance |
| Expiry (remember me) | **168 hours** (7 days) |

**Claims embedded in the token:**

| Claim | Description |
|---|---|
| `NameIdentifier` | Staff member's Employee ID (`EDU-YYYY-XXXX`) |
| `Name` (ClaimTypes) | Login username (lowercase) |
| `name` | Full display name |
| `email` | Email address |

### 4.3 Endpoint Authentication Matrix

| Controller | Endpoint | Auth |
|---|---|---|
| Auth | `POST /api/v1/auth/login` | Public |
| Auth | `POST /api/v1/auth/logout` | JWT |
| Auth | `POST /api/v1/auth/change-password` | JWT |
| Auth | `POST /api/v1/auth/forgot-password` | Public |
| Auth | `POST /api/v1/auth/reset-password` | Public |
| Admissions | `POST /api/admissions/register` | JWT |
| Students | `GET /api/v1/students` | JWT |
| Students | `GET /api/v1/students/{studentId}` | JWT |
| Faculty | `POST /api/v1/faculty/onboard` | JWT |
| Faculty | `GET /api/v1/faculty` | JWT |
| Profile | All endpoints | JWT |
| Notifications | `GET /api/v1/notifications` | JWT |
| Search | `GET /api/v1/search` | JWT |
| Health | `GET /health` | Public |

### 4.4 CORS Policy

Named policy `"CorsPolicy"` allows:
- Origins: `Cors:AllowedOrigins` config (e.g. `http://localhost:4200`)
- Methods: Any
- Headers: Any
- Credentials: Allowed

---

## 5. API Endpoints

> **Conventions:** All responses use `Content-Type: application/json`. All timestamps are ISO 8601 UTC (`DateTimeOffset`).

---

### 5.1 Authentication — `/api/v1/auth`

#### `POST /api/v1/auth/login`

Authenticates a staff member and returns a JWT session token.

**Auth required:** No

**Request Body:**

```json
{
  "staffId": "erodriguez_staff",
  "password": "securePassword123",
  "rememberMe": false
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `staffId` | `string` | Yes | Username or employee ID |
| `password` | `string` | Yes | Account password |
| `rememberMe` | `boolean` | No | If `true`, token expires in 168 hours instead of 1 hour |

**Responses:**

`200 OK` — Successful login:

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresIn": 3600,
  "user": {
    "employeeId": "EDU-2024-0082",
    "username": "erodriguez_staff",
    "name": "Dr. Elena Rodriguez",
    "email": "e.rodriguez@academic.edu",
    "role": "Admissions Officer",
    "phone": "+1 (555) 019-2834",
    "dept": "Admissions & Enrollment",
    "lastPasswordReset": "Jun 15, 2026",
    "twoFactorEnabled": false,
    "lastLogin": "2026-09-03T14:52:00Z",
    "lastLoginIp": "192.168.1.5",
    "mustResetPassword": false
  }
}
```

`401 Unauthorized` — Invalid credentials:

```json
{
  "error": "Unauthorized",
  "detail": "Invalid staff ID or password.",
  "traceId": "0HNA..."
}
```

> **Note:** Login events are recorded as `StaffLoggedIn` domain events, capturing login time and IP address for the audit log.

---

#### `POST /api/v1/auth/logout`

Invalidates the session. Since authentication is stateless JWT, the client must discard the token.

**Auth required:** Yes

**Responses:**

`200 OK`:

```json
{ "message": "Logged out successfully" }
```

---

#### `POST /api/v1/auth/change-password`

Updates the password of the currently authenticated staff member. Verifies the current password against Firebase before updating.

**Auth required:** Yes

**Request Body:**

```json
{
  "currentPassword": "securePassword123",
  "newPassword": "newSecurePassword123"
}
```

| Field | Type | Required | Constraints | Description |
|---|---|---|---|---|
| `currentPassword` | `string` | Yes | — | Current password |
| `newPassword` | `string` | Yes | min length 6 | New password |

**Responses:** `200 OK`, `400 Bad Request` (wrong password or Firebase failure), `401 Unauthorized`

> **Domain event emitted:** `StaffPasswordChanged` — sets `mustResetPassword` to `false`.

---

#### `POST /api/v1/auth/forgot-password`

Initiates a password reset by dispatching an OOB code to the staff member's email via Firebase.

**Auth required:** No

**Request Body:**

```json
{ "emailOrStaffId": "e.rodriguez@academic.edu" }
```

**Responses:**

`200 OK` — Always (to prevent user enumeration):

```json
{
  "message": "If an account with that email or staff ID exists, a password reset link has been sent to the registered email address."
}
```

> **Security Note:** Returns a generic success regardless of account existence, preventing user enumeration attacks.

---

#### `POST /api/v1/auth/reset-password`

Completes the password reset using the OOB verification code received by email.

**Auth required:** No

**Request Body:**

```json
{
  "token": "4a7b9c...",
  "newPassword": "newSuperSecret123!",
  "emailOrStaffId": "e.rodriguez@academic.edu"
}
```

| Field | Type | Required | Constraints | Description |
|---|---|---|---|---|
| `token` | `string` | Yes | — | OOB reset code from email |
| `newPassword` | `string` | Yes | min length 6 | New password |
| `emailOrStaffId` | `string` | No | — | For dev/mock mode or audit tracking |

**Responses:** `200 OK`, `400 Bad Request` (invalid/expired token)

---

### 5.2 Admissions — `/api/admissions`

#### `POST /api/admissions/register`

Registers a new student and starts the admissions review process. Orchestrates four domain commands in sequence:

1. `StartAdmissionCommand` — creates the admission aggregate
2. `AddGuardianCommand` — attaches the primary parent/guardian
3. `SubmitAdmissionCommand` — formally submits the application
4. `CreateNotificationCommand` — notifies the admissions officer

**Auth required:** Yes

**Request Body:**

```json
{
  "studentName": "James William Cooper",
  "studentDob": "2015-08-20T00:00:00Z",
  "studentGrade": "8",
  "prevYear": "2025-2026",
  "parentName": "Sarah Cooper",
  "parentRelation": "Mother",
  "parentPhone": "+1 (555) 123-4567",
  "parentEmail": "s.cooper@email.com"
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `studentName` | `string` | Yes | Full name of the student |
| `studentDob` | `DateTimeOffset` | Yes | Date of birth (age validation: 3–18 years) |
| `studentGrade` | `string` | Yes | Requested grade (e.g. `"8"`) |
| `prevYear` | `string` | No | Prior academic year (default: `"2026-2027"`) |
| `parentName` | `string` | Yes | Primary guardian's full name |
| `parentRelation` | `string` | Yes | Relationship (e.g. `"Mother"`, `"Father"`) |
| `parentPhone` | `string` | Yes | Guardian's phone number |
| `parentEmail` | `string` | Yes | Guardian's email address |

**Responses:**

`201 Created`:

```json
{
  "registrationId": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Pending Review",
  "registrationDate": "2026-09-03T14:52:00Z",
  "studentId": "STU-2026-4839"
}
```

`400 Bad Request` — Domain invariant violation, `401 Unauthorized`

> **Domain invariants enforced:**
> - Student must be **3–18 years old** (enforced in `KidDetails.Create`)
> - A primary guardian is required before submission
> - Each `AdmissionAggregate` can only be started once

---

### 5.3 Students — `/api/v1/students`

#### `GET /api/v1/students`

Returns a paginated, filterable list of enrolled students.

**Auth required:** Yes

**Query Parameters:**

| Parameter | Type | Default | Description |
|---|---|---|---|
| `page` | `integer` | `1` | Page number (1-based) |
| `limit` | `integer` | `8` | Records per page |
| `status` | `string` | — | `Active`, `Pending`, `On Leave`, `Graduated` |
| `search` | `string` | — | Matches student name or student ID |

**Responses:**

`200 OK`:

```json
{
  "students": [
    {
      "name": "James William Cooper",
      "studentId": "STU-2024-0412",
      "gradeClass": "Grade 8-B",
      "enrollmentDate": "Aug 15, 2024",
      "status": "Active"
    }
  ],
  "totalStudents": 152,
  "page": 1,
  "pageSize": 8,
  "totalPages": 19
}
```

---

#### `GET /api/v1/students/{studentId}`

Returns comprehensive details for a single student.

**Auth required:** Yes

**Path Parameters:**

| Parameter | Format | Example |
|---|---|---|
| `studentId` | `STU-YYYY-XXXX` | `STU-2024-0412` |

**Responses:**

`200 OK`:

```json
{
  "name": "James William Cooper",
  "studentId": "STU-2024-0412",
  "profileImage": null,
  "status": "Active",
  "joinDate": "Aug 15, 2024",
  "personalInformation": {
    "dateOfBirth": "2010-03-22T00:00:00Z",
    "gender": "Male",
    "address": "123 Maple Street, Springfield",
    "medicalNotes": null
  },
  "academicStanding": {
    "currentGrade": "Grade 8-B",
    "academicYear": "2024-2025",
    "subjectPerformance": [
      { "subject": "Mathematics", "percentage": 92.5 },
      { "subject": "Science", "percentage": 88.0 }
    ]
  },
  "parentalContact": {
    "guardianName": "Sarah Cooper",
    "relationship": "Mother",
    "phoneNumber": "+1 (555) 123-4567",
    "email": "s.cooper@email.com",
    "profileImage": null
  },
  "enrollmentHistory": [
    {
      "grade": "Grade 7-A",
      "dateRange": "Aug 2023 - Jun 2024",
      "status": "Completed",
      "notes": null
    }
  ]
}
```

`400 Bad Request` — Invalid student ID format (must match `STU-YYYY-XXXX`)
`404 Not Found` — Student not found

---

### 5.4 Faculty — `/api/v1/faculty`

#### `POST /api/v1/faculty/onboard`

Onboards a new faculty member. Automatically generates a unique employee ID and uses the email as the login username.

**Auth required:** Yes

**Request Body:**

```json
{
  "teacherName": "Jane Smith",
  "teacherRole": "Mathematics Teacher",
  "teacherDept": "Science & Mathematics",
  "teacherEmail": "j.smith@academic.edu",
  "contactNumber": "+1 (555) 014-9876",
  "professionalBio": "Jane Smith has over 10 years of experience...",
  "photoUrl": "https://images.academic.edu/photos/jsmith.jpg"
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `teacherName` | `string` | Yes | Full name |
| `teacherRole` | `string` | Yes | Professional role |
| `teacherDept` | `string` | Yes | Department |
| `teacherEmail` | `string` (email) | Yes | Email (also used as username) |
| `contactNumber` | `string` | No | Phone number |
| `professionalBio` | `string` | No | Short biography |
| `photoUrl` | `string` | No | Profile photo URL |

**Responses:**

`201 Created`:

```json
{
  "staffId": "EDU-2026-8742",
  "onboardingStatus": "Active",
  "onboardedAt": "2026-09-03T14:52:00Z"
}
```

`400 Bad Request`, `401 Unauthorized`

> Newly onboarded staff have `mustResetPassword: true`, prompting a mandatory password change on first login.

---

#### `GET /api/v1/faculty`

Returns a paginated, filterable list of faculty members.

**Auth required:** Yes

**Query Parameters:**

| Parameter | Type | Default | Description |
|---|---|---|---|
| `page` | `integer` | `1` | Page number |
| `limit` | `integer` | `8` | Records per page |
| `status` | `string` | — | `Active`, `Onboarding`, `On Leave` |
| `department` | `string` | — | `Mathematics`, `Science`, `Humanities`, etc. |
| `search` | `string` | — | Name, email, role, or employee ID |

**Responses:**

`200 OK`:

```json
{
  "teachers": [
    {
      "employeeId": "EDU-2024-0082",
      "name": "Dr. Elena Rodriguez",
      "email": "e.rodriguez@academic.edu",
      "contact": "+1 (555) 019-2834",
      "qualification": "Admissions Officer",
      "department": "Admissions & Enrollment",
      "status": "Active",
      "photoUrl": null,
      "username": "e.rodriguez@academic.edu"
    }
  ],
  "totalTeachers": 28,
  "page": 1,
  "pageSize": 8,
  "totalPages": 4
}
```

---

### 5.5 Profile — `/api/v1/profile`

All Profile endpoints operate on the currently authenticated user's identity (from JWT claims).

#### `GET /api/v1/profile`

Retrieves the profile of the currently logged-in staff member.

**Auth required:** Yes

**Responses:** `200 OK` ([UserProfile](#userprofile)), `401 Unauthorized`, `404 Not Found`

---

#### `PUT /api/v1/profile`

Updates specific profile fields. All fields are optional (patch semantics).

**Auth required:** Yes

**Request Body:**

```json
{
  "name": "Dr. Elena Rodriguez",
  "email": "e.rodriguez@academic.edu",
  "role": "Admissions Officer",
  "phone": "+1 (555) 019-2834",
  "dept": "Admissions & Enrollment"
}
```

**Responses:** `200 OK` (updated [UserProfile](#userprofile)), `400 Bad Request`, `401 Unauthorized`, `404 Not Found`

> **Domain event emitted:** `StaffProfileUpdated`

---

#### `GET /api/v1/profile/classes`

Retrieves all class assignments for the currently authenticated teacher.

**Auth required:** Yes

**Responses:**

`200 OK`:

```json
[
  {
    "classId": "550e8400-e29b-41d4-a716-446655440000",
    "className": "AP Calculus BC",
    "studentCount": 24,
    "scheduleTime": "09:00 AM - 10:30 AM",
    "room": "Room 304",
    "scheduleDays": "Mon, Wed, Fri"
  }
]
```

---

#### `POST /api/v1/profile/classes/request`

Submits a class assignment request. The assignment is instantly approved to provide immediate feedback.

**Auth required:** Yes

**Request Body:**

```json
{
  "className": "AP Calculus BC",
  "room": "Room 304",
  "scheduleDays": "Mon, Wed, Fri",
  "scheduleTime": "09:00 AM - 10:30 AM"
}
```

**Responses:**

`201 Created`:

```json
{
  "requestId": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Pending"
}
```

---

#### `GET /api/v1/profile/notifications`

Retrieves notification preferences of the current user.

**Auth required:** Yes

**Responses:**

`200 OK`:

```json
{
  "emailAlerts": true,
  "systemMessages": true,
  "weeklySummary": false
}
```

---

#### `PUT /api/v1/profile/notifications`

Updates notification preferences of the current user.

**Auth required:** Yes

**Request/Response Body:** [NotificationSettings](#notificationsettings)

> **Domain event emitted:** `StaffNotificationsUpdated`

---

### 5.6 Notifications — `/api/v1/notifications`

#### `GET /api/v1/notifications`

Retrieves all system notifications for the currently authenticated staff member.

**Auth required:** Yes

**Responses:**

`200 OK`:

```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "title": "New Student Application",
    "message": "James William Cooper has submitted a registration request for Grade 8.",
    "type": "info",
    "createdAt": "2026-09-03T14:52:00Z",
    "read": false
  }
]
```

| Field | Type | Description |
|---|---|---|
| `id` | `Guid` | Unique notification ID |
| `title` | `string` | Short notification title |
| `message` | `string` | Detailed notification body |
| `type` | `string` | `info`, `warning`, `success`, `error` |
| `createdAt` | `DateTimeOffset` | Creation timestamp |
| `read` | `boolean` | Whether the notification has been read |

---

### 5.7 Search — `/api/v1/search`

#### `GET /api/v1/search`

Executes a global search across students, teachers, and classes.

**Auth required:** Yes

**Query Parameters:**

| Parameter | Type | Required | Description |
|---|---|---|---|
| `q` | `string` | Yes | Search term (non-empty) |

**Responses:**

`200 OK`:

```json
{
  "students": [
    { "studentId": "STU-2026-4839", "studentName": "James William Cooper", "grade": "8" }
  ],
  "teachers": [
    { "employeeId": "EDU-2024-0082", "teacherName": "Dr. Elena Rodriguez", "department": "Admissions & Enrollment" }
  ],
  "classes": [
    {
      "classId": "550e8400-e29b-41d4-a716-446655440000",
      "className": "AP Calculus BC",
      "studentCount": 24,
      "scheduleTime": "09:00 AM - 10:30 AM",
      "room": "Room 304",
      "scheduleDays": "Mon, Wed, Fri"
    }
  ]
}
```

`400 Bad Request` — `q` is missing or empty, `401 Unauthorized`

---

### 5.8 Infrastructure — `/health`

#### `GET /health`

Returns health status of the API and its critical dependencies.

**Auth required:** No

**Responses:**

`200 OK`:

```json
{
  "status": "Healthy",
  "service": "SchoolAdmissions.API",
  "version": "1.0.0",
  "framework": "EventFlow 0.85.5 + PostgreSQL",
  "timestamp": "2026-09-03T14:52:00Z",
  "dependencies": {
    "database": "Connected & Migrated",
    "eventFlow": "Initialized"
  }
}
```

`503 Service Unavailable` — Dependency failure (database unreachable or EventFlow not initialized)
`500 Internal Server Error` — Unexpected error

---

## 6. Data Models

### UserProfile

| Field | Type | Example | Description |
|---|---|---|---|
| `employeeId` | `string` | `EDU-2024-0082` | Unique employee identifier |
| `username` | `string` | `erodriguez_staff` | Login username (lowercase) |
| `name` | `string` | `Dr. Elena Rodriguez` | Full display name |
| `email` | `string` | `e.rodriguez@academic.edu` | Official email |
| `role` | `string` | `Admissions Officer` | Job role/title |
| `phone` | `string` | `+1 (555) 019-2834` | Contact phone |
| `dept` | `string` | `Admissions & Enrollment` | Department |
| `lastPasswordReset` | `string?` | `Jun 15, 2026` | Human-readable date of last password reset |
| `twoFactorEnabled` | `boolean` | `false` | Whether 2FA is enabled |
| `lastLogin` | `DateTimeOffset?` | `2026-09-03T14:52:00Z` | Timestamp of last login |
| `lastLoginIp` | `string?` | `192.168.1.5` | IP address of last login |
| `mustResetPassword` | `boolean` | `false` | Forces password change on next login |

### ErrorResponse

| Field | Type | Description |
|---|---|---|
| `error` | `string` | Machine-readable error category |
| `detail` | `string` | Human-readable explanation |
| `traceId` | `string` | ASP.NET Core request trace ID |

### NotificationSettings

| Field | Type | Description |
|---|---|---|
| `emailAlerts` | `boolean` | Receive alerts via email |
| `systemMessages` | `boolean` | Show in-app notifications |
| `weeklySummary` | `boolean` | Receive weekly digest email |

### StudentRegistrationResponse

| Field | Type | Description |
|---|---|---|
| `registrationId` | `Guid` | GUID of the new admission aggregate |
| `status` | `string` | Always `"Pending Review"` at creation |
| `registrationDate` | `DateTimeOffset` | Registration timestamp |
| `studentId` | `string` | Generated student ID (e.g. `STU-2026-4839`) |

---

## 7. Domain Model & Event Sourcing

### 7.1 Aggregates

The system has four domain aggregates. Each is the authoritative owner of its invariants and emits events to record state changes.

#### `AdmissionAggregate`

Governs the lifecycle of a single student admission application.

**Identity:** `AdmissionId`

**State machine:**

```
[Initial] ──StartApplication()──► Draft
   Draft ──AddGuardian()──►       Draft  (multiple allowed)
   Draft ──SubmitApplication()──► Submitted   (requires >= 1 primary guardian)
Submitted ──StartReview()──►     UnderReview
UnderReview ──ApproveApplication()──► Approved  [TERMINAL]
UnderReview ──RejectApplication()──►  Rejected  [TERMINAL]
```

**Events emitted:**

| Event | Triggered By | Key Payload |
|---|---|---|
| `AdmissionApplicationStarted` | `StartApplication()` | `KidDetails`, `AcademicYear`, `StartedAt` |
| `GuardianDetailsAdded` | `AddGuardian()` | `GuardianContact`, `AddedAt` |
| `AdmissionApplicationSubmitted` | `SubmitApplication()` | `SubmittedAt` |
| `AdmissionApplicationUnderReview` | `StartReview()` | `ReviewedByOfficerId`, `ReviewStartedAt` |
| `AdmissionApplicationApproved` | `ApproveApplication()` | `ApprovedByOfficerId`, `Remarks`, `ApprovedAt` |
| `AdmissionApplicationRejected` | `RejectApplication()` | `RejectedByOfficerId`, `RejectionReason`, `RejectedAt` |

**Domain invariants:**

| Invariant | Exception | Description |
|---|---|---|
| Age 3–18 years | `DomainException` | Enforced in `KidDetails.Create` |
| Cannot start twice | `InvalidStateTransitionException` | Idempotency guard |
| Cannot add guardian after submission | `InvalidStateTransitionException` | Status must be `Draft` |
| Primary guardian required | `MissingPrimaryGuardianException` | At least one primary guardian before submission |
| Cannot act on finalized application | `ApplicationFinalizedException` | `Approved` and `Rejected` are terminal |

---

#### `StaffAggregate`

Governs the lifecycle of a staff/faculty account.

**Identity:** `StaffId`

**Events emitted:**

| Event | Triggered By | Key Payload |
|---|---|---|
| `StaffCreated` | `Create()` | Full staff profile data |
| `StaffProfileUpdated` | `UpdateProfile()` | Name, email, role, phone, dept |
| `StaffNotificationsUpdated` | `UpdateNotifications()` | EmailAlerts, SystemMessages, WeeklySummary |
| `StaffPasswordChanged` | `ChangePassword()` | `LastPasswordReset` date |
| `StaffLoggedIn` | `RecordLogin()` | `LoginTime`, `LoginIp` |

---

#### `ClassAssignmentAggregate`

Links a teacher to a class schedule.

**Identity:** `ClassAssignmentId` | **Events:** `ClassAssignmentCreated`

---

#### `NotificationAggregate`

Governs a single in-system notification record.

**Identity:** `NotificationId` | **Events:** `NotificationCreated`

---

### 7.2 Value Objects

#### `KidDetails`

| Field | Type | Description |
|---|---|---|
| `Name` | `string` | Student's full name |
| `DateOfBirth` | `DateTimeOffset` | Date of birth |
| `Grade` | `string` | Requested grade level |

Constructed via `KidDetails.Create()` — validates the 3–18 year age range.

#### `GuardianContact`

| Field | Type | Description |
|---|---|---|
| `Name` | `string` | Guardian's full name |
| `Relation` | `string` | Relationship to student |
| `Phone` | `string` | Contact phone number |
| `Email` | `string` | Contact email address |
| `IsPrimary` | `bool` | Whether this is the primary guardian |

#### `ApplicationStatus`

```
Draft → Submitted → UnderReview → Approved (terminal)
                              → Rejected (terminal)
```

---

### 7.3 Read Models (Projections)

Read models subscribe to domain events and maintain flat SQL projection tables — the **only** data source for query handlers.

| Projection | Subscribes To | Used By |
|---|---|---|
| Admission read model | Admission events | Admission queries |
| Staff / Teacher read model | Staff events | `GET /api/v1/faculty`, `GET /api/v1/profile` |
| Student registry read model | Admission events → student format | `GET /api/v1/students` |
| Class assignment read model | `ClassAssignmentCreated` | `GET /api/v1/profile/classes` |
| Notification read model | `NotificationCreated` | `GET /api/v1/notifications` |

---

## 8. Error Handling

### 8.1 Global Exception Handler

A middleware safety net catches any `DomainException` and returns:

```http
HTTP 400 Bad Request
Content-Type: application/json

{
  "error": "Domain Invariant Violation",
  "detail": "<domain exception message>",
  "traceId": "<ASP.NET Core trace ID>"
}
```

### 8.2 Standard HTTP Status Codes

| Code | Meaning | Common Causes |
|---|---|---|
| `200 OK` | Successful read or action | Successful GET, logout, password ops |
| `201 Created` | Resource created | Student registration, faculty onboarding, class request |
| `400 Bad Request` | Client error / domain violation | Invalid input, invariant failure |
| `401 Unauthorized` | Token missing, invalid, or expired | No/bad Authorization header |
| `404 Not Found` | Resource does not exist | Unknown student ID, profile not found |
| `500 Internal Server Error` | Unexpected server error | Unhandled exceptions |
| `503 Service Unavailable` | Dependency failure | Database unreachable, EventFlow not initialized |

### 8.3 Domain Exception Types

| Exception Class | HTTP Code | When Thrown |
|---|---|---|
| `DomainException` (base) | 400 | Base for all domain violations |
| `InvalidStateTransitionException` | 400 | Illegal command for current aggregate state |
| `MissingPrimaryGuardianException` | 400 | Submission without a primary guardian |
| `ApplicationFinalizedException` | 400 | Any action on an Approved/Rejected application |

---

## 9. Configuration Reference

### 9.1 Connection Strings

```json
{
  "ConnectionStrings": {
    "PostgreSQL": "Host=localhost;Port=5432;Database=SchoolManagement;Username=postgres;Password=${DB_PASSWORD}"
  }
}
```

> **Security:** Never commit plaintext passwords. Use environment variable substitution, Docker secrets, or a secrets manager in production.

### 9.2 JWT Settings

| Key | Description | Example |
|---|---|---|
| `Jwt:Key` | HMAC-SHA256 signing key (min 32 chars) | `StAcademicSchoolManagement...` |
| `Jwt:Issuer` | Token issuer claim | `http://localhost:8080` |
| `Jwt:Audience` | Token audience claim | `http://localhost:4200` |

### 9.3 CORS Settings

| Key | Description |
|---|---|
| `Cors:AllowedOrigins` | Array of allowed origins, e.g. `["http://localhost:4200"]` |

### 9.4 Firebase Settings

| Key | Description |
|---|---|
| `Firebase:ProjectId` | Firebase project identifier |
| `Firebase:ApiKey` | Firebase Web API key |
| `Firebase:BypassSignatureValidation` | `true` = skip Firebase calls (development only) |
| `Firebase:SignInEndpoint` | URL for `signInWithPassword` |
| `Firebase:UpdateEndpoint` | URL for `accounts:update` |
| `Firebase:SendOobCodeEndpoint` | URL for `accounts:sendOobCode` |
| `Firebase:ResetPasswordEndpoint` | URL for `accounts:resetPassword` |

> **Important:** Set `BypassSignatureValidation: false` in production environments.

### 9.5 Logging

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "EventFlow": "Information"
    }
  }
}
```

---

## 10. Deployment Architecture

### 10.1 Docker

The API ships with a multi-stage `Dockerfile` at `api/src/SchoolAdmissions.API/Dockerfile`.

### 10.2 Startup Services

Two hosted services run on startup before accepting requests:

1. **`DatabaseMigratorService`** — Runs PostgreSQL schema migrations (EventFlow event store tables).
2. **`SeedingService`** — Seeds a default staff/admin user if the database is empty.

### 10.3 Development API Explorers

Available in the `Development` environment:

| UI | URL | Description |
|---|---|---|
| **Scalar** | `/scalar/v1` | Modern API reference (DeepSpace theme) |
| **Swagger UI** | `/swagger` | Classic Swagger UI |
| **OpenAPI JSON** | `/openapi/v1.json` | Raw OpenAPI 3.x specification |

### 10.4 Infrastructure Dependencies

| Dependency | Purpose | Required |
|---|---|---|
| PostgreSQL | Event store + read model projections | Yes |
| Firebase Authentication | Password storage and verification | Yes (production) |
| .NET 10 Runtime | Application host | Yes |

---

## 11. Appendix: ID Formats & Conventions

### ID Formats

| Entity | Format | Example | Generation |
|---|---|---|---|
| Student | `STU-YYYY-XXXX` | `STU-2026-4839` | Random 4-digit suffix, server-generated at registration |
| Staff / Employee | `EDU-YYYY-XXXX` | `EDU-2026-8742` | Random 4-digit suffix, server-generated at onboarding |
| Admission Aggregate | EventFlow UUID | `admission-<uuid>` | `AdmissionId.New` |
| Staff Aggregate | EventFlow UUID | `staff-<uuid>` | `StaffId.New` |
| Class Assignment | EventFlow UUID | `classassignment-<uuid>` | `ClassAssignmentId.New` |
| Notification | EventFlow UUID | `notification-<uuid>` | `NotificationId.New` |
| ClassId (API response) | `Guid` | `550e8400-...` | Parsed via `IdentityGuidParser.ParseGuid()` |

### Timestamp Conventions

- All timestamps use `DateTimeOffset` (ISO 8601 UTC: `2026-09-03T14:52:00Z`)
- Human-readable dates (e.g. `Jun 15, 2026`) appear only in display fields like `lastPasswordReset`

### Username Conventions

- Staff usernames are derived from email, normalized to lowercase
- Example: `j.smith@academic.edu` is stored as `j.smith@academic.edu`

---

*Generated: 2026-09-03. For the interactive API reference, visit `/scalar/v1` or `/swagger` in a running development environment.*
