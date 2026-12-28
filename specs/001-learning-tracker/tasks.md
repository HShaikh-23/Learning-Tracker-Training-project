# Tasks: Learning Tracker

**Input**: [spec.md](./spec.md), [plan.md](./plan.md), [research.md](./research.md),
[data-model.md](./data-model.md), [OpenAPI contract](./contracts/openapi.yaml), and
[quickstart.md](./quickstart.md).

**Blocking gate**: Verify the constitution-required `###-feature-name` branch and
pass `/speckit-analyze` before implementation. Constitution v5.0.0 requires the Host
composition root and independent layer projects described in [plan.md](./plan.md).

**Format**: `- [ ] Tnnn [P?] [USn?] action and path`. `[P]` means work can run in
parallel after its prerequisites. Story labels map to the specification. Paths are
relative to the repository root.

**Test-first execution**: Each behavior task includes its tests and implementation in
one checkbox: write a compiling failing test, observe the failure, implement the
behavior, then make the test pass. Do not mark the task complete until the four
constitution-required build/test commands pass. Minimal compiling scaffolds are
permitted to establish the failing case. Bootstrap is one atomic task so it can
establish all four commands before its checkbox is completed.

## Phase 1: Domain & Core Logic

Completed setup tasks T001 and T007 describe the original .NET 8 / EF Core 9
bootstrap; the current target is .NET 10 / EF Core 10, as specified in the plan.

### Setup and foundational prerequisites

- [X] T001 Check the .NET 8 SDK, Node.js/npm and Java prerequisites in `specs/001-learning-tracker/quickstart.md`; then scaffold `backend/LearningTracker.sln`, the Domain, Application, Infrastructure, Api and Host projects, backend test projects with xUnit, FluentAssertions and WebApplicationFactory, and `frontend/package.json` with React 18, Vite, strict TypeScript, Tailwind, TanStack Query, Vitest and React Testing Library. Pin dependencies, configure one-shot tests, add a meaningful tested frontend loading/error shell in `frontend/src/App.tsx`, and establish passing `dotnet build`, `dotnet test`, `npm run build` and `npm test` commands.
- [X] T002 After T001, test and configure the project-reference graph in `backend/tests/LearningTracker.Domain.Tests/ArchitectureTests.cs`, the test project files, and `backend/src/` project files: the four named layers have no inter-layer project references, Domain has no other project or application-framework references, and Host composes the layers; tests may reference the layers they exercise. Create neutral Application and Api ports in `backend/src/LearningTracker.Application/Abstractions/` and `backend/src/LearningTracker.Api/Contracts/`; verify the graph against constitution v3.0.0.

### US1: Manage learners (FR-001–FR-003)

- [X] T003 [P] [US1] Write failing validation and identity tests in `backend/tests/LearningTracker.Domain.Tests/LearnerTests.cs`, then implement learner creation and updates in `backend/src/LearningTracker.Domain/Learner.cs` using [data-model.md](./data-model.md) for `Learner.id`, `Learner.name`, `Learner.email`, and `Learner.normalizedEmail`; test whitespace, invalid email, normalized email and immutable identity.

### US2: Track courses (FR-004–FR-007)

- [X] T004 [P] [US2] Write failing course identity, title, status, due-date and transition tests in `backend/tests/LearningTracker.Domain.Tests/CourseTests.cs`, then implement `backend/src/LearningTracker.Domain/Course.cs` and `backend/src/LearningTracker.Domain/CourseStatus.cs` using [data-model.md](./data-model.md) for `Course.id`, `Course.learnerId`, `Course.title`, `Course.status`, and `Course.dueDate`.

### US3: View learner progress (FR-008–FR-010)

- [X] T005 [US3] After T004, write failing summary tests in `backend/tests/LearningTracker.Domain.Tests/LearnerSummaryTests.cs`, then implement `backend/src/LearningTracker.Domain/LearnerSummary.cs` using [data-model.md](./data-model.md) for `Learner summary.learnerId`, `Learner summary.percentComplete`, and `Learner summary.overdueCount`; accept a UTC date and cover empty courses, date boundaries, completed past-due courses and 1 of 8 rounding to 13%.

## Phase 2: EF Core Persistence & SQLite

### Shared persistence foundation

- [X] T006 After T002, establish the SQLite persistence foundation in `backend/src/LearningTracker.Infrastructure/TrackerDbContext.cs` and Host connection/clock settings in `backend/src/LearningTracker.Host/`, including foreign keys, local storage, durable initialization-state mapping and design-time context creation. The original EF Core 8 baseline is upgraded by T007.
- [X] T007 After T006, upgrade the SQLite provider in `backend/src/LearningTracker.Infrastructure/LearningTracker.Infrastructure.csproj`, Design package in `backend/src/LearningTracker.Host/LearningTracker.Host.csproj` and `dotnet-ef` in `.config/dotnet-tools.json` to matching EF Core 9 versions; verify the existing SQLite and clock tests in `backend/tests/LearningTracker.Api.Tests/PersistenceFoundationTests.cs`, design-time context creation, and all four build/test gates.

### US1: Learner persistence and application service

- [X] T008 [US1] After T003 and T007, write failing SQLite tests in `backend/tests/LearningTracker.Api.Tests/LearnerPersistenceTests.cs`, then implement learner records, unique index and repository operations in `backend/src/LearningTracker.Infrastructure/TrackerDbContext.cs` and `backend/src/LearningTracker.Infrastructure/LearnerRepository.cs`; use [data-model.md](./data-model.md) for `Learner.id`, `Learner.name`, `Learner.email`, and `Learner.normalizedEmail`, and test case-insensitive duplicates, same-record updates and concurrent writes.

### US2: Course persistence

- [X] T009 [US2] After T004, T006 and T008, write failing SQLite relationship tests in `backend/tests/LearningTracker.Api.Tests/CoursePersistenceTests.cs`, then implement course records, UTC date persistence, required ownership and cascade deletion in `backend/src/LearningTracker.Infrastructure/TrackerDbContext.cs` and `backend/src/LearningTracker.Infrastructure/CourseRepository.cs`; use [data-model.md](./data-model.md) for `Course.id`, `Course.learnerId`, `Course.title`, `Course.status`, and `Course.dueDate`.
- [X] T010 After T008 and T009, write a failing fresh-database migration test in `backend/tests/LearningTracker.Api.Tests/SqliteMigrationTests.cs`, then create and apply the initial EF migration in `backend/src/LearningTracker.Infrastructure/Migrations/`; verify schema, empty initialization-state storage, uniqueness, foreign keys and cascade behavior.

### Shared first-run sample data (FR-013)

- [X] T011 After T010, write failing SQLite initialization tests in `backend/tests/LearningTracker.Api.Tests/SeedDataTests.cs`, then implement normal-start initialization in `backend/src/LearningTracker.Infrastructure/SeedData.cs` and invoke it from `backend/src/LearningTracker.Host/Program.cs`. When there is no initialization record and no learner or course records, including for a previously existing empty database, use the injected UTC clock and [data-model.md](./data-model.md) to create exactly 3 learners and 8 courses with all three statuses, at least 2 incomplete courses due before the UTC initialization date, a course due on that date and a learner with no courses; use valid sample emails distinct from `alex@example.com`. Persist the completed state atomically with the data; if user records exist, preserve them and durably record a skipped state. Neither completed nor skipped state may seed again, even after all records are deleted. Test fresh and previously existing empty databases, all requested counts and date boundaries, restarts after edits and deletion, an existing populated database followed by deletion, failure rollback and retry, and no seeding or state completion during EF design-time migration commands. Surface initialization failures through structured logs and verify the failure is logged.

### Application services

- [X] T012 [P] [US1] After T002, T003 and T007, write failing application-service tests in `backend/tests/LearningTracker.Domain.Tests/LearnerServiceTests.cs`, then implement learner CRUD and conflict handling through Application-owned ports in `backend/src/LearningTracker.Application/LearnerService.cs`, without referencing other layer projects.
- [X] T013 [P] [US2] After T002, T004 and T007, write failing application-service tests in `backend/tests/LearningTracker.Domain.Tests/CourseServiceTests.cs`, then implement course CRUD and ownership checks through Application-owned ports in `backend/src/LearningTracker.Application/CourseService.cs`, without referencing other layer projects.

### US3: Summary retrieval

- [X] T014 [P] [US3] After T002, T005 and T007, write failing summary-service tests using an injected clock in `backend/tests/LearningTracker.Domain.Tests/SummaryServiceTests.cs`, then implement per-request UTC date resolution and course retrieval through ports in `backend/src/LearningTracker.Application/SummaryService.cs`.

## Phase 3: Minimal API & Integration Tests

### Shared HTTP foundation

- [X] T015 After T002, T006, T010 and T011, test and configure loopback-oriented startup, dependency injection, structured failure logging and structured problem responses in `backend/src/LearningTracker.Host/Program.cs` and `backend/src/LearningTracker.Api/ProblemResponses.cs`; verify startup and request failures are surfaced through structured logs without silent catches. Preserve first-start initialization, expose the Host entry point to tests and create a Host-based `WebApplicationFactory` with an open SQLite in-memory connection and replaceable clock in `backend/tests/LearningTracker.Api.Tests/ApiFactory.cs`. Do not add authentication or business calculations.

### US1: Learner endpoints

- [X] T016 [US1] After T010, T012 and T015, write failing integration and OpenAPI conformance tests for all five learner operations in `backend/tests/LearningTracker.Api.Tests/LearnerEndpointsTests.cs`, then implement Api-owned ports and routes in `backend/src/LearningTracker.Api/LearnerEndpoints.cs` and Host adapters in `backend/src/LearningTracker.Host/`; cover invalid input, 404, duplicate-email 409, no-auth access and cascade deletion.

### US2: Course endpoints

- [X] T017 [US2] After T010, T013 and T015, write failing integration and OpenAPI conformance tests for all five course operations in `backend/tests/LearningTracker.Api.Tests/CourseEndpointsTests.cs`, then implement Api-owned ports and routes in `backend/src/LearningTracker.Api/CourseEndpoints.cs` and Host adapters in `backend/src/LearningTracker.Host/`; cover invalid fields, unknown learners, cross-learner access and deletion.

### US3: Summary endpoint

- [X] T018 [US3] After T010, T014 and T015, write failing summary endpoint and OpenAPI conformance tests in `backend/tests/LearningTracker.Api.Tests/SummaryEndpointsTests.cs`, then implement the Api-owned port and route in `backend/src/LearningTracker.Api/SummaryEndpoints.cs` and Host adapters in `backend/src/LearningTracker.Host/`; test UTC boundaries, empty courses, rounding, 404 and 1,000-course correctness without moving calculations out of Domain.

## Phase 4: React Frontend & Vitest

### Shared frontend foundation

- [X] T019 After T001, configure and test OpenAPI Generator TypeScript Fetch generation from `specs/001-learning-tracker/contracts/openapi.yaml` in `frontend/package.json`, emitting to untracked `frontend/src/api/generated/`; configure the generated client and `/api` loopback proxy in `frontend/src/api/client.ts` and `frontend/vite.config.ts`. Strict compilation must pass and committed code must contain no `any`, `@ts-ignore` or untyped fetch wrappers.

### US1: Learner interface

- [X] T020 [US1] After T016 and T019, implement the learner list, forms and generated-client queries in `frontend/src/components/LearnerList.tsx`, `frontend/src/components/AddLearnerModal.tsx` and `frontend/src/api/learners.ts`; compose them in `frontend/src/App.tsx` and cover create, update, delete and error feedback in `frontend/tests/Tracker.test.tsx`.

### US2: Course interface

- [X] T021 [US2] After T017, T019 and T020, implement course controls and generated-client queries in `frontend/src/components/LearnerDetail.tsx`, `frontend/src/components/AddCourseModal.tsx`, `frontend/src/components/OverdueFilter.tsx` and `frontend/src/api/courses.ts`; cover course ownership, create, status changes, edit, delete and validation errors in `frontend/tests/Tracker.test.tsx` and the API integration tests.

### US3: Summary interface

- [X] T022 [US3] After T018, T019 and T021, implement the summary query and display in `frontend/src/components/LearnerDetail.tsx` and `frontend/src/api/summary.ts`; cover empty summaries, displayed values and refresh after course changes in `frontend/tests/Tracker.test.tsx`.

## Phase 5: End-to-End Verification

### User-story acceptance

- [X] T023 [US1] After T021, execute the learner creation, update, conflict and deletion scenarios in `specs/001-learning-tracker/spec.md` and `specs/001-learning-tracker/quickstart.md`; use the course UI to add an associated course before deleting the learner, verify the course record is deleted from SQLite, and record results.
- [X] T024 [US2] After T021, execute course creation, editing, status-change and deletion scenarios in `specs/001-learning-tracker/spec.md`; verify cross-learner access is rejected and record results.
- [X] T025 [US3] After T022, execute summary and first-start sample-data scenarios in `specs/001-learning-tracker/quickstart.md`, `backend/tests/LearningTracker.Api.Tests/SummaryEndpointsTests.cs` and `backend/tests/LearningTracker.Api.Tests/SeedDataTests.cs`, including UTC midnight, exact-half rounding, no courses and 1,000 courses; record outcomes.

### Cross-cutting completion

- [X] T026 After T022, run backend and frontend build and test commands in `specs/001-learning-tracker/quickstart.md`; resolve warnings, test failures and OpenAPI conformance failures without weakening the gates.
- [X] T027 After T023–T025, verify at least 90% of the acceptance scenarios in `specs/001-learning-tracker/spec.md` are directly covered by automated tests; record the scenario-to-test mapping and numerator/denominator in the change review.
- [X] T028 After T022, record the SC-001 and SC-003 user-check disposition in `specs/001-learning-tracker/quickstart.md`. For this training POC, the 20-person SC-003 study is waived and deferred; report SC-001 timing as unmeasured rather than claiming either threshold passed.
- [X] T029 After T023–T028, review `specs/001-learning-tracker/plan.md` and `specs/001-learning-tracker/quickstart.md` against finished behavior, check FR traceability and the resolved architecture decision, and document the local-only deployment risks and .NET 10 support lifecycle.

## Dependencies & Execution Order

### Phase and story dependencies

- Verify the required feature branch and run `/speckit-analyze` before T001. T001 is
  an atomic bootstrap; T002 follows it.
- T003 and T004 follow T002 and can run in parallel. T005 follows T004.
- T006 follows T002; T007 follows T006; T008 follows T003 and T007; T009 follows T004, T006 and T008;
  T010 follows T008 and T009; T011 follows T010. T008 and T009 share the EF context
  and are serialized.
- T012, T013 and T014 can run in parallel after T007 and their stated domain and port
  prerequisites are complete. T015 follows T011; T016, T017 and T018 each follow
  their respective service and T015. Serialize Host registrations because those
  tasks share Host files.
- T019 follows T001. T020 follows T016 and T019, and is independently demoable.
  T021 follows T020 and T017; T022 follows T021 and T018. They are serialized because
  they modify `frontend/src/App.tsx`.
- T023 follows T021 so its learner-deletion check can create an associated course.
  T024 follows T021 and T025 follows T022. T026–T029 are the final cross-cutting gates.

### Story slices and independent tests

| Story | Independent test | Dependencies |
|-------|------------------|--------------|
| US1 | Create, list, update and remove a learner without authentication; verify validation, uniqueness and deletion in the composed UI. | Shared foundation and the US2 course model/mapping T004 and T009 support the independent US1 demo; full end-to-end cascade verification in T023 also requires the course UI in T021. |
| US2 | With a seeded learner, create, edit and remove owned courses; verify statuses, dates and ownership. | Learner persistence and the learner UI shell; not the summary UI. |
| US3 | On first start, verify the sample dataset and that edits and deletions survive a restart; independently check empty, known-status and UTC-boundary summaries. | Learner/course models and persistence, plus T011 for sample initialization; its API can be tested independently of the frontend. |

### Parallel examples

- After T002, T003 and T004 may run in parallel in different Domain and test files.
- After their stated prerequisites, T012, T013 and T014 may run in parallel in
  separate application-service and test files.
- Parallel tasks coordinate their red-test work and mark completion only after the
  combined suite and all four required build/test commands are green.
- T016–T018 and T020–T022 must be serialized where they touch shared Host or App files.

## Implementation Strategy

1. Verify the feature branch; run `/speckit-analyze`; then complete atomic bootstrap.
2. Deliver T020 as the US1 learner demo, including the course model and persistence
   needed for cascade, but without requiring the course or summary interface.
3. Deliver and independently test US2, then US3; integrate and execute Phase 5.
