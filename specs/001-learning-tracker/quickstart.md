# Learning Tracker Quickstart

The application provides SQLite persistence and first-start sample data, an ASP.NET
Core Minimal API, and a React frontend. The API requires no authentication and is
intended for local loopback use only.
See [data model](./data-model.md) and
[OpenAPI contract](./contracts/openapi.yaml) for rules and payloads.

## Prerequisites

- .NET 10 SDK; Node.js 22.22.2 or newer in 22.x, 24.15.0 or newer in 24.x, or 26+
  with npm; Java 11 or later for the OpenAPI Generator CLI.
- .NET 10 and EF Core 10 are LTS releases supported through 2028-11-14. This no-auth
  app is for local loopback use; do not expose it on an untrusted network.

## Setup and run

From the repository root, restore the .NET solution and local EF tool. Normal Host
startup applies migrations and initializes sample data once; `dotnet ef` commands
apply schema changes without seeding.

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

Open the loopback URL printed by Vite. Its local development proxy routes `/api`
to `http://127.0.0.1:5000`. The generated client targets `/api`. In Development,
the Host exposes the generated OpenAPI document at
`http://127.0.0.1:5000/openapi/v1.json`.

## Required build and test gates

Run from the repository root after implementation:

```powershell
Push-Location .\backend
dotnet build -c Release -warnaserror
dotnet test -c Release -warnaserror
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
   (1 of 8 = 13%), an empty learner, and a 1,000-course fixture.

## Acceptance evidence and traceability

Manual smoke checks on a temporary SQLite database (2026-12-28 UTC):

- Created Alex, updated the name to Alex Lee, and confirmed a case-insensitive duplicate
  email was rejected with HTTP 409.
- Added two completed courses, one incomplete course due yesterday, and one due today;
  the UI showed 50% complete and 1 overdue. Completing the overdue course changed the
  summary to 75% and 0 overdue. Deleting a completed course changed it to 67% and
  0 overdue.
- Requests to get, update, or delete Alex's course through a different learner all
  returned HTTP 404.
- Deleted Alex after adding courses. The learner and course-list endpoints returned
  HTTP 404, and SQLite contained zero learner and course rows for Alex.
- `SeedDataTests.SeedsFreshAndExistingEmptyDatabases` verifies the fresh-start dataset
  requirements. The manual acceptance database was not pristine, so its current seed
  rows were not used as first-start evidence.

The 14 specification acceptance scenarios are directly covered by these automated tests:

| Scenario | Automated evidence |
|-----------|--------------------|
| US1-1: create and list learner | `LearnerEndpointsTests.CreatesGetsUpdatesAndDeletesLearner`; `Tracker.test.tsx` learner creation |
| US1-2: update learner | `LearnerEndpointsTests.CreatesGetsUpdatesAndDeletesLearner`; `Tracker.test.tsx` learner update |
| US1-3: delete learner and courses | `LearnerEndpointsTests.DeletingLearnerCascadesToCourses` |
| US2-1: create course for learner | `CourseEndpointsTests.ListsCreatesGetsUpdatesAndDeletesCourseWithDateOnlyPayloads`; `Tracker.test.tsx` course creation |
| US2-2: change course status | `CourseEndpointsTests.ListsCreatesGetsUpdatesAndDeletesCourseWithDateOnlyPayloads`; `Tracker.test.tsx` course update |
| US2-3: delete course and refresh summary | `CourseEndpointsTests.DeletingCourseRemovesItFromListAndRecalculatesSummary` |
| US3-1: 2 of 4 completed gives 50% | `SummaryEndpointsTests.CalculatesFiftyPercentForTwoOfFourCompletedCourses` |
| US3-2: overdue date/status rules | `SummaryEndpointsTests.UsesUtcCalendarDateAndExcludesCompletedPastDueCourses` |
| US3-3: empty learner summary | `SummaryEndpointsTests.ReturnsZerosForLearnerWithoutCourses` |
| US3-4: due today is not overdue | `SummaryEndpointsTests.DoesNotCountIncompleteCourseDueTodayAsOverdue` |
| US3-5: 1 of 8 rounds to 13% | `SummaryEndpointsTests.RoundsOneOfEightCompletedCoursesToThirteenPercent` |
| US3-6: first-start seed requirements | `SeedDataTests.SeedsFreshAndExistingEmptyDatabases` |
| US3-7: edits/deletions persist without reseeding | `SeedDataTests.HostUsesInjectedUtcDateAndPreservesEditsAcrossRestarts`; `SeedDataTests.SeedsFreshAndExistingEmptyDatabases` |
| US3-8: existing data is preserved and skipped | `SeedDataTests.ExistingDataIsPreservedAndPermanentlySkipped` |

**Automated acceptance coverage: 14/14 scenarios (100%).**

## Training POC success-criteria disposition

- **SC-001**: The create-learner-and-course flow worked in the manual smoke check, but
  elapsed time was not recorded; the under-2-minute threshold is unmeasured.
- **SC-003**: The 20-person first-attempt study was waived for this training POC.
  No participants were recruited; SC-003 remains deferred and unmeasured. Automated
  tests do not establish this human usability threshold.
