# Phase 1 Quickstart: Future Implementation Validation

This guide describes the intended completed application. The Phase 1 scaffold exists;
the migrations, endpoints, and full frontend workflows below remain future tasks.
See [data model](./data-model.md) and
[OpenAPI contract](./contracts/openapi.yaml) for rules and payloads.
The Host composition root follows constitution v2.0.0. Verify the required feature
branch and pass `/speckit-analyze` before starting implementation.

## Prerequisites

- .NET 8 SDK; Node.js 22.22.2 or newer in 22.x, 24.15.0 or newer in 24.x, or 26+
  with npm; Java 11 or later for the OpenAPI Generator CLI.
- The planning machine listed only the .NET 11 SDK; install the .NET 8 SDK before
  following this guide.
- .NET 8 is out of support since 2026-11-10. This no-auth app is for local loopback use;
  do not expose it on an untrusted network.

## Setup and run

From the repository root, after implementation and lockfiles/tool manifest exist:
Host must reference the EF Core 8 Design package and register the context at design
time, or provide a design-time context factory. The local tool manifest must pin a
matching `dotnet-ef` 8.x version.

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

On a normal application start with an empty database and no initialization record,
including an existing empty database, verify exactly 3 sample learners and 8 courses,
all three statuses, at least 2 overdue courses, a course due on that day's UTC date, and
a learner with no courses. Restart after editing or deleting a sample record and verify
it is not restored. An existing populated database without an initialization record is
preserved and permanently skipped, even if its records are later deleted. Sample due
dates remain fixed after initialization; “due today” applies to the UTC date of the
initialization.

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
