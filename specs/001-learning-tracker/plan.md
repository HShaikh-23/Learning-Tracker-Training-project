# Implementation Plan: Learning Tracker

**Branch**: `001-learning-tracker` (feature identifier; no Git repository is present)
| **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

Deliver learner and course management and a per-learner summary. A contract-first .NET
Minimal API supplies a React interface; domain logic computes completion and overdue
counts using the UTC calendar date. No authentication is added.

## Technical Context

**Language/Version**: C# 12 / .NET 8; TypeScript 5 in strict mode.

**Primary Dependencies**: ASP.NET Core Minimal API (routing and HTTP); EF Core 8 with
SQLite (persistence and migrations); React 18 (interface); Vite (build and local
development); Tailwind CSS (styling); TanStack Query (server-state management);
OpenAPI Generator TypeScript Fetch client (generated typed API access). These are
mandated by the constitution or needed to meet its contract-first client requirement.

**Storage**: Local SQLite database; EF Core migrations; persist due dates as UTC calendar
dates without local-time conversion.

**Testing**: xUnit and FluentAssertions for domain rules; WebApplicationFactory and
SQLite for endpoint and persistence integration; Vitest and React Testing Library for
UI; contract checks against the authoritative OpenAPI document.

**Target Platform**: Local development on supported .NET and Node.js host platforms;
modern browsers. Production or internet-facing deployment is outside this feature.

**Project Type**: Web application with a local HTTP service and browser frontend.

**Performance Goals**: Meet SC-001 through SC-005 in the spec, including correct
summaries for 1,000 courses; no unrequested latency or concurrency target is assumed.

**Constraints**: No auth, accounts, roles, email delivery, notifications, or
multi-tenancy. Bind development services to loopback by default; unauthenticated access
provides no protection on an untrusted network. .NET 8 reached end of support on
2026-11-10; use is explicitly requested and constitution-mandated, but it no longer
receives security updates. Do not treat this plan as approval for public deployment.

**Scale/Scope**: One local small-team or individual installation; learner and course
CRUD and per-learner summaries; 1,000-course correctness fixture.

## Constitution Check

*GATE: evaluated before Phase 0 and after Phase 1.*

| Principle | Pre-design | Post-design |
|-----------|------------|-------------|
| Spec before code | PASS: numbered requirements and clarification session exist; no implementation in this phase. | PASS: deliverables are limited to planning; implementation follows tasks and analysis. |
| Layered architecture | EXCEPTION: stated dependency arrows conflict with conventional inward project references; user chose the exception below. | PASS WITH DOCUMENTED EXCEPTION: business calculations remain in framework-independent Domain; endpoints contain no business logic. |
| Typed contracts | PASS: authoritative OpenAPI and generated strict TypeScript client planned. | PASS: [OpenAPI](./contracts/openapi.yaml) is the source of truth; contract conformance and client generation are gates. |
| Simplicity and scope | PASS: mandated stack and no-auth scope retained. | PASS: no extra account, notification, or tenancy features; dependencies justified above. |
| Testable by default | PASS: unit, endpoint, frontend, build, and test gates planned. | PASS: domain boundaries, all HTTP operations, UI flows, and required build/test commands are included below. |

These are design gates, not claims that code has already passed tests. The documented
architecture exception must be reviewed in the feature plan and pull request. The
unsupported runtime risk remains open and does not change the explicitly requested target.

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
│   └── LearningTracker.Api/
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

**Structure Decision**: Separate backend projects and frontend retain clear domain,
application, persistence, HTTP, and presentation boundaries. Actual project references
are described in Complexity Tracking, not implied by the directory order.

## Numbered Phases

### Phase 0: Research

Complete: [research.md](./research.md) records framework support, contract-first
generation, UTC dates, testing, and the dependency-direction exception.

### Phase 1: Design and Contracts

Complete: [data-model.md](./data-model.md), [OpenAPI contract](./contracts/openapi.yaml),
and [quickstart.md](./quickstart.md) define persistence invariants, behavior, interface,
and future validation. Re-evaluate the constitution gates above after design.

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

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Constitution II literally states project dependency direction `Domain → Application → Infrastructure → Api`. The user selected conventional inward references on 2026-12-23. | Keep Domain framework-independent while the API invokes application use cases: Application references Domain; Infrastructure references Application and Domain; Api references Application and Infrastructure for composition. Domain references no other project. | Literal outward project references prevent straightforward API-to-domain orchestration without extra inversion/composition machinery and transitively entangle the domain with infrastructure. |
