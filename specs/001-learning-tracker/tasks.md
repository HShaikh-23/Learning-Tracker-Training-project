# Tasks: Learning Tracker

**Input**: [spec.md](./spec.md), [plan.md](./plan.md), [research.md](./research.md),
[data-model.md](./data-model.md), [OpenAPI contract](./contracts/openapi.yaml), and
[quickstart.md](./quickstart.md).

**Blocking gate**: Do not start implementation until the proposed Host composition
root is resolved against the unchanged constitution and `/speckit-analyze` passes.
The host design is a candidate, not an approved architecture.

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

### Setup and foundational prerequisites

- [ ] T001 Check the .NET 8 SDK, Node.js/npm and Java prerequisites in `specs/001-learning-tracker/quickstart.md`; then scaffold `backend/LearningTracker.sln`, the Domain, Application, Infrastructure, Api and proposed Host projects, backend test projects with xUnit, FluentAssertions and WebApplicationFactory, and `frontend/package.json` with React 18, Vite, strict TypeScript, Tailwind, TanStack Query, Vitest and React Testing Library. Pin dependencies, configure one-shot tests, add a meaningful tested frontend loading/error shell in `frontend/src/App.tsx`, and establish passing `dotnet build`, `dotnet test`, `npm run build` and `npm test` commands.
- [ ] T002 After T001, test and configure the approved project-reference graph in `backend/tests/LearningTracker.Domain.Tests/ArchitectureTests.cs`, the test project files, and `backend/src/` project files: the four named layers have no inter-layer project references, Domain has no project or framework references, and the proposed Host alone composes the layers; tests may reference the layers they exercise. Create neutral Application and Api ports in `backend/src/LearningTracker.Application/Abstractions/` and `backend/src/LearningTracker.Api/Contracts/`; verify the graph and Host's placement satisfy the resolved constitution gate.

### US1: Manage learners (FR-001–FR-003)

- [ ] T003 [P] [US1] Write failing validation and identity tests in `backend/tests/LearningTracker.Domain.Tests/LearnerTests.cs`, then implement learner creation and updates in `backend/src/LearningTracker.Domain/Learner.cs` using [data-model.md](./data-model.md) for `Learner.id`, `Learner.name`, `Learner.email`, and `Learner.normalizedEmail`; test whitespace, invalid email, normalized email and immutable identity.

### US2: Track courses (FR-004–FR-007)

- [ ] T004 [P] [US2] Write failing course identity, title, status, due-date and transition tests in `backend/tests/LearningTracker.Domain.Tests/CourseTests.cs`, then implement `backend/src/LearningTracker.Domain/Course.cs` and `backend/src/LearningTracker.Domain/CourseStatus.cs` using [data-model.md](./data-model.md) for `Course.id`, `Course.learnerId`, `Course.title`, `Course.status`, and `Course.dueDate`.

### US3: View learner progress (FR-008–FR-010)

- [ ] T005 [US3] After T004, write failing summary tests in `backend/tests/LearningTracker.Domain.Tests/LearnerSummaryTests.cs`, then implement `backend/src/LearningTracker.Domain/LearnerSummary.cs` using [data-model.md](./data-model.md) for `Learner summary.learnerId`, `Learner summary.percentComplete`, and `Learner summary.overdueCount`; accept a UTC date and cover empty courses, date boundaries, completed past-due courses and 1 of 8 rounding to 13%.

## Phase 2: EF Core Persistence & SQLite

### Shared persistence foundation

- [ ] T006 After T002, add EF Core 8 SQLite and design-time migration dependencies in `backend/src/LearningTracker.Infrastructure/LearningTracker.Infrastructure.csproj` and `.config/dotnet-tools.json`; test and configure `backend/src/LearningTracker.Infrastructure/TrackerDbContext.cs` and Host connection/clock settings in `backend/src/LearningTracker.Host/`, including SQLite foreign keys and local storage.

### US1: Learner persistence and application service

- [ ] T007 [US1] After T003 and T006, write failing SQLite tests in `backend/tests/LearningTracker.Api.Tests/LearnerPersistenceTests.cs`, then implement learner records, unique index and repository operations in `backend/src/LearningTracker.Infrastructure/TrackerDbContext.cs` and `backend/src/LearningTracker.Infrastructure/LearnerRepository.cs`; use [data-model.md](./data-model.md) for `Learner.id`, `Learner.name`, `Learner.email`, and `Learner.normalizedEmail`, and test case-insensitive duplicates, same-record updates and concurrent writes.

### US2: Course persistence

- [ ] T008 [US2] After T004, T006 and T007, write failing SQLite relationship tests in `backend/tests/LearningTracker.Api.Tests/CoursePersistenceTests.cs`, then implement course records, UTC date persistence, required ownership and cascade deletion in `backend/src/LearningTracker.Infrastructure/TrackerDbContext.cs` and `backend/src/LearningTracker.Infrastructure/CourseRepository.cs`; use [data-model.md](./data-model.md) for `Course.id`, `Course.learnerId`, `Course.title`, `Course.status`, and `Course.dueDate`.
- [ ] T009 After T007 and T008, write a failing fresh-database migration test in `backend/tests/LearningTracker.Api.Tests/SqliteMigrationTests.cs`, then create and apply the initial EF migration in `backend/src/LearningTracker.Infrastructure/Migrations/`; verify schema, uniqueness, foreign keys and cascade behavior.
- [ ] T010 [P] [US1] After T002 and T003, write failing application-service tests in `backend/tests/LearningTracker.Domain.Tests/LearnerServiceTests.cs`, then implement learner CRUD and conflict handling through Application-owned ports in `backend/src/LearningTracker.Application/LearnerService.cs`, without referencing other layer projects.
- [ ] T011 [P] [US2] After T002 and T004, write failing application-service tests in `backend/tests/LearningTracker.Domain.Tests/CourseServiceTests.cs`, then implement course CRUD and ownership checks through Application-owned ports in `backend/src/LearningTracker.Application/CourseService.cs`, without referencing other layer projects.

### US3: Summary retrieval

- [ ] T012 [P] [US3] After T002 and T005, write failing summary-service tests using an injected clock in `backend/tests/LearningTracker.Domain.Tests/SummaryServiceTests.cs`, then implement per-request UTC date resolution and course retrieval through ports in `backend/src/LearningTracker.Application/SummaryService.cs`.

## Phase 3: Minimal API & Integration Tests

### Shared HTTP foundation

- [ ] T013 After T002, T006 and T009, test and configure loopback-oriented startup, dependency injection and structured problem responses in `backend/src/LearningTracker.Host/Program.cs` and `backend/src/LearningTracker.Api/ProblemResponses.cs`; create a Host-based `WebApplicationFactory` with an open SQLite in-memory connection and replaceable clock in `backend/tests/LearningTracker.Api.Tests/ApiFactory.cs`. Do not add authentication or business calculations.

### US1: Learner endpoints

- [ ] T014 [US1] After T009, T010 and T013, write failing integration and OpenAPI conformance tests for all five learner operations in `backend/tests/LearningTracker.Api.Tests/LearnerEndpointsTests.cs`, then implement Api-owned ports and routes in `backend/src/LearningTracker.Api/LearnerEndpoints.cs` and Host adapters in `backend/src/LearningTracker.Host/`; cover invalid input, 404, duplicate-email 409, no-auth access and cascade deletion.

### US2: Course endpoints

- [ ] T015 [US2] After T009, T011 and T013, write failing integration and OpenAPI conformance tests for all five course operations in `backend/tests/LearningTracker.Api.Tests/CourseEndpointsTests.cs`, then implement Api-owned ports and routes in `backend/src/LearningTracker.Api/CourseEndpoints.cs` and Host adapters in `backend/src/LearningTracker.Host/`; cover invalid fields, unknown learners, cross-learner access and deletion.

### US3: Summary endpoint

- [ ] T016 [US3] After T009, T012 and T013, write failing summary endpoint and OpenAPI conformance tests in `backend/tests/LearningTracker.Api.Tests/SummaryEndpointsTests.cs`, then implement the Api-owned port and route in `backend/src/LearningTracker.Api/SummaryEndpoints.cs` and Host adapters in `backend/src/LearningTracker.Host/`; test UTC boundaries, empty courses, rounding, 404 and 1,000-course correctness without moving calculations out of Domain.

## Phase 4: React Frontend & Vitest

### Shared frontend foundation

- [ ] T017 After T001, configure and test OpenAPI Generator TypeScript Fetch generation from `specs/001-learning-tracker/contracts/openapi.yaml` in `frontend/package.json`, emitting to untracked `frontend/src/api/generated/`; configure the generated client and `/api` loopback proxy in `frontend/src/api/client.ts` and `frontend/vite.config.ts`. Strict compilation must pass and committed code must contain no `any`, `@ts-ignore` or untyped fetch wrappers.

### US1: Learner interface

- [ ] T018 [US1] After T014 and T017, write failing React tests in `frontend/tests/Learners.test.tsx`, then implement learner list, forms and generated-client queries in `frontend/src/pages/Learners.tsx` and `frontend/src/api/learners.ts`; compose the learner journey in `frontend/src/App.tsx` now, without waiting for US2 or US3, and test creation, update, deletion and error feedback.

### US2: Course interface

- [ ] T019 [US2] After T015, T017 and T018, write failing React tests in `frontend/tests/Courses.test.tsx`, then implement course controls and generated-client queries in `frontend/src/components/Courses.tsx` and `frontend/src/api/courses.ts`; integrate them into `frontend/src/App.tsx` and test ownership, creation, status changes, editing, deletion and validation errors.

### US3: Summary interface

- [ ] T020 [US3] After T016, T017 and T019, write failing React tests in `frontend/tests/Summary.test.tsx`, then implement the summary display and invalidation in `frontend/src/components/Summary.tsx` and `frontend/src/api/summary.ts`; integrate it into `frontend/src/App.tsx` and test empty summaries, displayed values and refresh after course changes.

## Phase 5: End-to-End Verification

### User-story acceptance

- [ ] T021 [US1] After T018, execute the learner creation, update, conflict and deletion scenarios in `specs/001-learning-tracker/spec.md` and `specs/001-learning-tracker/quickstart.md`; verify associated-course deletion and record results.
- [ ] T022 [US2] After T019, execute course creation, editing, status-change and deletion scenarios in `specs/001-learning-tracker/spec.md`; verify cross-learner access is rejected and record results.
- [ ] T023 [US3] After T020, execute summary scenarios in `specs/001-learning-tracker/quickstart.md` and `backend/tests/LearningTracker.Api.Tests/SummaryEndpointsTests.cs`, including UTC midnight, exact-half rounding, no courses and 1,000 courses; record outcomes.

### Cross-cutting completion

- [ ] T024 After T020, run backend and frontend build and test commands in `specs/001-learning-tracker/quickstart.md`; resolve warnings, test failures and OpenAPI conformance failures without weakening the gates.
- [ ] T025 After T021–T023, verify at least 90% of the acceptance scenarios in `specs/001-learning-tracker/spec.md` are directly covered by automated tests; record the scenario-to-test mapping and numerator/denominator in the change review.
- [ ] T026 After T020, conduct SC-001 and SC-003 user checks from `specs/001-learning-tracker/spec.md`; recruit at least 20 intended users who have not previously used the application, record unassisted first-attempt success counts, sample size and elapsed times, and report unmet or unmeasured thresholds rather than claiming success.
- [ ] T027 After T021–T026, review `specs/001-learning-tracker/plan.md` and `specs/001-learning-tracker/quickstart.md` against finished behavior, check FR traceability and the resolved architecture decision, and document the local-only .NET 8 risk.

## Dependencies & Execution Order

### Phase and story dependencies

- Resolve the constitution gate and run `/speckit-analyze` before T001. T001 is an
  atomic bootstrap; T002 follows it.
- T003 and T004 follow T002 and can run in parallel. T005 follows T004.
- T006 follows T002; T007 follows T003 and T006; T008 follows T004, T006 and T007;
  T009 follows T007 and T008. T007 and T008 share the EF context and are serialized.
- T010, T011 and T012 can run in parallel once their stated domain and port
  prerequisites are complete. T013 follows T009; T014, T015 and T016 each follow
  their respective service and T013. Serialize Host registrations because those
  tasks share Host files.
- T017 follows T001. T018 follows T014 and T017, and is independently demoable.
  T019 follows T018 and T015; T020 follows T019 and T016. They are serialized because
  they modify `frontend/src/App.tsx`.
- T021, T022 and T023 verify their own completed stories. T024–T027 are the final
  cross-cutting gates.

### Story slices and independent tests

| Story | Independent test | Dependencies |
|-------|------------------|--------------|
| US1 | Create, list, update and remove a learner without authentication; verify validation, uniqueness and deletion in the composed UI. | Shared foundation and the US2 course model/mapping T004 and T008 needed for the initial migration and cascade; US2 endpoints and UI are not required. |
| US2 | With a seeded learner, create, edit and remove owned courses; verify statuses, dates and ownership. | Learner persistence and the learner UI shell; not the summary UI. |
| US3 | With seeded learner/course records, independently check empty, known-status and UTC-boundary summaries. | Learner/course models and persistence; its API can be tested independently of the frontend. |

### Parallel examples

- After T002, T003 and T004 may run in parallel in different Domain and test files.
- After their stated prerequisites, T010, T011 and T012 may run in parallel in
  separate application-service and test files.
- Parallel tasks coordinate their red-test work and mark completion only after the
  combined suite and all four required build/test commands are green.
- T014–T016 and T018–T020 must be serialized where they touch shared Host or App files.

## Implementation Strategy

1. Resolve the architecture gate; run `/speckit-analyze`; then complete atomic bootstrap.
2. Deliver T018 as the US1 learner demo, including the course model and persistence
   needed for cascade, but without requiring the course or summary interface.
3. Deliver and independently test US2, then US3; integrate and execute Phase 5.
