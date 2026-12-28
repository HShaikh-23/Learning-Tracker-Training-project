# Implementation Plan: Learning Tracker

**Branch**: `001-learning-tracker` | **Feature**: `001-learning-tracker`
| **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

Deliver learner and course management and a per-learner summary. A contract-first .NET
Minimal API supplies a React interface; domain logic computes completion and overdue
counts using the UTC calendar date. No authentication is added.

## Technical Context

**Language/Version**: C# 14 / .NET 10; TypeScript 5 in strict mode.

**Primary Dependencies**: ASP.NET Core 10 Minimal API (routing, HTTP, validation and
OpenAPI document generation via `Microsoft.AspNetCore.OpenApi`); EF Core 10 with
SQLite (persistence and migrations); React 18 (interface); Vite (build and local
development); Tailwind CSS (styling); TanStack Query (server-state management);
OpenAPI Generator TypeScript Fetch client (generated typed API access). The matching
`dotnet-ef` tool and EF Core Design package in Host support design-time migrations.
These are mandated by the constitution or needed for persistence, development, or
its contract-first client requirement.

**Storage**: Local SQLite database; EF Core migrations; persist due dates as UTC calendar
dates without local-time conversion. On a normal start without an initialization record,
atomically insert the FR-013 sample data and persist initialization state if the database
is empty, including an already-existing empty database. Otherwise, preserve existing data
and persist a skipped state. Do not reseed after either outcome.

**Testing**: xUnit and FluentAssertions for domain rules; WebApplicationFactory and
SQLite for endpoint and persistence integration; Vitest and React Testing Library for
UI; contract checks against the authoritative OpenAPI document. Verify startup and
request failures are surfaced through structured logs, including initialization failures.

**Target Platform**: Local development on supported .NET and Node.js host platforms;
modern browsers. Production or internet-facing deployment is outside this feature.

**Project Type**: Web application with a local HTTP service and browser frontend.

**Performance Goals**: Meet SC-001 through SC-005 in the spec, including correct
summaries for 1,000 courses; no unrequested latency or concurrency target is assumed.

**Constraints**: No auth, accounts, roles, email delivery, notifications, or
multi-tenancy. Bind development services to loopback by default; unauthenticated access
provides no protection on an untrusted network. .NET 10 and EF Core 10 are LTS releases
supported through 2028-11-14; keep their security updates current. Do not treat this plan
as approval for public deployment.

**Scale/Scope**: One local small-team or individual installation; learner and course
CRUD and per-learner summaries; 1,000-course correctness fixture.

## Constitution Check

*GATE: evaluated before Phase 0 and after Phase 1.*

| Principle | Pre-design | Post-design |
|-----------|------------|-------------|
| Spec before code | PASS: numbered requirements and clarification session exist; no implementation in this phase. | CONDITIONAL: planning is complete; verify the constitution-required `###-feature-name` branch and pass analysis before implementation. |
| Layered architecture | PASS: constitution v5.0.0 explicitly requires four independent layer projects and a separate composition Host. | PASS: the Host design below matches those boundaries; architecture tests will verify project references during implementation. |
| Typed contracts | PASS: authoritative OpenAPI and generated strict TypeScript client planned. | PASS: [OpenAPI](./contracts/openapi.yaml) is the source of truth; contract conformance and client generation are gates. |
| Simplicity and scope | PASS: mandated stack and no-auth scope retained. | PASS: no extra account, notification, or tenancy features; dependencies justified above. |
| Testable by default | PASS: unit, endpoint, frontend, build, and test gates planned. | PASS: domain boundaries, all HTTP operations, UI flows, and required build/test commands are included below. |

These are design gates, not claims that code has already passed tests. Constitution
v5.0.0 authorizes the Host composition root. The current branch is `001-learning-tracker`;
verify the feature branch and pass `/speckit-analyze` before implementation. The
local-only deployment constraint remains in effect on the supported LTS target.

## Project Structure

### Documentation (this feature)

```text
specs/001-learning-tracker/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── openapi.yaml
└── tasks.md                 # Later /speckit-tasks output
```

### Source Code (repository root)

```text
backend/
├── LearningTracker.sln
├── src/
│   ├── LearningTracker.Domain/
│   ├── LearningTracker.Application/
│   ├── LearningTracker.Infrastructure/
│   ├── LearningTracker.Api/
│   └── LearningTracker.Host/  # Composition root and executable
└── tests/
    ├── LearningTracker.Domain.Tests/
    └── LearningTracker.Api.Tests/
frontend/
├── src/
│   ├── api/                 # Generated client plus typed integration
│   ├── components/
│   └── pages/
└── tests/
```

**Structure Decision**: The design keeps the four named layers separately compiled,
with no references between them, and gives Domain no project or framework references.
Api defines transport-facing ports; Application defines use-case, domain-operation and
persistence ports using framework-independent types; Infrastructure provides EF Core
operations over its own persistence records. A separate Host executable references all
four projects and supplies adapters between their ports and types. API endpoints call
ports only; application services orchestrate via ports; domain rules and summary
calculations remain in Domain. Host adapters map and delegate without business rules.
The host provides dependency injection, configuration and the injectable UTC clock.

Constitution v5.0.0 explicitly permits Host to reference the layers. Host adapters
must map and delegate only; architecture tests must reject inter-layer references and
application-framework references from Domain.

## Numbered Phases

### Phase 0: Research

[research.md](./research.md) records framework support, contract-first generation,
UTC dates, testing, and the authorized composition-root design.

### Phase 1: Design and Contracts

[data-model.md](./data-model.md), [OpenAPI contract](./contracts/openapi.yaml), and
[quickstart.md](./quickstart.md) define persistence invariants, behavior, interface,
and future validation. The composition-root design passes the architecture review.

### Phase 2: Implementation Preparation

Use `/speckit-tasks` to produce dependency-ordered tasks with FR traceability and tests;
run `/speckit-analyze` before implementation. This phase is not performed by this command.

### Phase 3: Implementation and Validation

After the analysis gate, implement domain rules and tests, persistence and HTTP contract,
generated client and UI, then run all constitution-required build/test gates and the
quickstart scenarios. Every API operation requires an integration test. Validate the
1,000-course dataset, UTC boundaries, exact-half rounding, duplicate email handling,
delete cascade, and no-auth access.

## Complexity Tracking

No constitution exception is required. The additional Host and its adapters implement
constitution v5.0.0's explicit composition requirement; no business logic belongs in
the Host. A simpler direct layer-reference chain would violate the constitution.
