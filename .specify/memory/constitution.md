<!--
Sync Impact Report:
- Version change: 2.0.0 -> 3.0.0
- Modified constraints: Platform & Data Constraints (EF Core 8 -> EF Core 9)
- Added sections: none
- Removed sections: none
- Deferred TODOs: align the feature plan, tooling, and implementation with EF Core 9
-->

# Learning Tracker Constitution

## Core Principles

### I. Spec Before Code
Every feature begins as a written specification with testable acceptance criteria.
Implementation does not begin until `spec.md` has passed `/clarify` and `plan.md` is
complete. Code that cannot be traced to a numbered functional requirement (FR-###) is
out of scope and is removed, not kept "for later."

### II. Layered .NET Architecture
`Domain`, `Application`, `Infrastructure`, and `Api` MUST be separate projects and
MUST NOT reference one another. `Domain` MUST contain entities and business rules only,
MUST NOT reference any other project, and MUST NOT reference application frameworks
such as ASP.NET Core or EF Core.

A separate `Host` project MUST compose the four layers and MAY reference each of them.
It MUST limit its responsibilities to application startup, configuration, dependency
registration, clock provision, and adapters that map and delegate between layer-owned
ports and types. `Host` adapters and `Api` endpoints MUST NOT contain business logic.
Application services MUST orchestrate through framework-independent ports; summary
calculations (% complete and overdue count) MUST live in `Domain` and have unit tests.
Test projects MAY reference any layer or `Host`.

These boundaries prevent framework coupling in `Domain` while allowing the application
to compose independently compiled layers.

### III. Typed Contracts End-to-End
The API is contract-first. A single OpenAPI document is the source of truth for every
endpoint. React consumes a generated TypeScript client. TypeScript compiles in `strict`
mode; `any`, `@ts-ignore`, and hand-written untyped `fetch` wrappers are forbidden in
committed code.

### IV. Simplicity & Honest Scope (YAGNI)
This is a greenfield mini app. Choose the smallest solution that satisfies the spec:
Minimal APIs over MVC controllers, SQLite for local persistence, TanStack Query over a
global state library. Authentication, roles, email, notifications, and multi-tenancy
are explicitly out of scope and MUST NOT be added unless a functional requirement
demands them. Every new dependency is justified in `plan.md` under Technical Context.

### V. Testable by Default
Every business rule has a unit test. Every API endpoint has at least one integration
test. A task is complete only when `dotnet build`, `dotnet test`, `npm run build`, and
`npm test` all pass with no warnings treated as acceptable. Silent catch blocks are
prohibited; failures surface through structured logs.

## Platform & Data Constraints

**Backend:** C# 12 / .NET 8 (LTS), ASP.NET Core Minimal API, EF Core 9, SQLite (dev).
**Frontend:** React 18, TypeScript 5 (strict), Vite, Tailwind CSS, TanStack Query.
**Testing:** xUnit + FluentAssertions + `WebApplicationFactory`; Vitest + React Testing Library.
**Dates:** stored as UTC; "overdue" is computed server-side against UTC today so browser
timezone never changes a result. A course is overdue only when status is not `Completed`
AND its due date is strictly before today (UTC).
**Identifiers:** `Guid` primary keys; sequential integer IDs are never exposed.
**Validation:** performed server-side on every write; the client-side validation is a
convenience only and never the authority.

## Development Workflow

1. `/constitution` — ratify or amend this document.
2. `/specify <idea>` — produce `specs/[###-feature]/spec.md`; branch as `###-feature-name`.
3. `/clarify` — resolve ambiguities; spec is updated before any planning occurs.
4. `/plan <stack>` — produce `plan.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`.
5. `/tasks` — produce dependency-ordered `tasks.md`.
6. `/analyze` — cross-check spec ↔ plan ↔ tasks; this is the compliance gate.
7. `/implement` — execute tasks; each task ends in a green build and test run.

Pull requests cite the FR IDs they satisfy. Any deviation from a principle requires a
row in the plan's **Complexity Tracking** table explaining why the simpler alternative
was rejected. `/analyze` violations block `/implement`.

## Governance

This constitution supersedes ad-hoc coding preferences and individual convenience.
Amendments require a written proposal, a semantic version bump (MAJOR for a removed or
redefined principle, MINOR for a new principle or section, PATCH for clarification), and
a dated entry in the Version History. All feature plans and pull requests must verify
compliance with the principles above before merge.

**Version**: 3.0.0 | **Ratified**: 2026-12-23 | **Last Amended**: 2026-12-24

### Version History
- 3.0.0 (2026-12-24): Replaced the EF Core 8 platform requirement with EF Core 9.
- 2.0.0 (2026-12-24): Redefined layer dependencies and authorized a separate composition host.
- 1.0.0 (2026-12-23): Initial ratification for the Learning Tracker greenfield mini app.