# Phase 1 Quickstart: Future Implementation Validation

This guide describes the intended implemented application; the source projects and
commands below do not exist yet. See [data model](./data-model.md) and
[OpenAPI contract](./contracts/openapi.yaml) for rules and payloads.
The proposed Host project is conditional on resolving the architecture gate in
[plan.md](./plan.md); do not start implementation while that gate is blocked.

## Prerequisites

- .NET 8 SDK and a supported Node.js/npm release compatible with the selected frontend
  tooling; a Java runtime if required by the pinned OpenAPI Generator.
- The planning machine listed only the .NET 11 SDK; install the .NET 8 SDK before
  following this guide.
- .NET 8 is out of support since 2026-11-10. This no-auth app is for local loopback use;
  do not expose it on an untrusted network.

## Setup and run

From the repository root, after implementation and lockfiles/tool manifest exist:

```powershell
dotnet restore .\backend\LearningTracker.sln
dotnet tool restore
dotnet ef database update --project .\backend\src\LearningTracker.Infrastructure --startup-project .\backend\src\LearningTracker.Host
Push-Location .\frontend
npm ci
npm run generate:client
Pop-Location
dotnet run --project .\backend\src\LearningTracker.Host -- --urls http://127.0.0.1:5000
```

In a second terminal:

```powershell
Set-Location .\frontend
npm run dev -- --host 127.0.0.1
```

Open the loopback URL printed by Vite. Its local development proxy must route `/api`
to `http://127.0.0.1:5000`. The generated client must target `/api`.

## Required build and test gates

Run from the repository root after implementation:

```powershell
Push-Location .\backend
dotnet build -warnaserror
dotnet test -warnaserror
Pop-Location
Push-Location .\frontend
npm run generate:client
npm run build
npm test
Pop-Location
```

The test command must run once and exit. Fail the gate on build warnings, failed
tests, OpenAPI/HTTP mismatches, client generation errors, or strict TypeScript errors.
Backend tests must cover every HTTP operation and the SQLite migration.

## End-to-end checks

1. Without signing in, create learner `Alex` with `alex@example.com`; verify it appears
   in the learner list. A case-only duplicate email must produce a visible conflict.
2. Add four courses: two completed, one incomplete due yesterday UTC, and one incomplete
   due today UTC. View the summary: **50% complete, 1 overdue**.
3. Change the overdue course to completed; verify **75% complete, 0 overdue**. Delete a
   course and confirm the summary recalculates.
4. Delete the learner and confirm the learner and associated courses are unavailable.
5. Automated tests use an injected UTC clock to cover midnight, exact-half rounding
   (1 of 8 = 13%), an empty learner, and a 1,000-course fixture. Execute the specified
   timed usability and first-attempt checks for SC-001 and SC-003 separately. For SC-003,
   recruit at least 20 intended users who have not previously used the application;
   record unassisted first-attempt successes and the sample size. At least 95% must
   succeed (19 of 20 for a sample of 20). Report this as a sample result.
