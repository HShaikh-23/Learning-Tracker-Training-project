# Feature Specification: Learning Tracker

**Feature Branch**: `001-learning-tracker`

**Created**: 2026-12-23

**Status**: Draft

**Input**: User description: "Learning Tracker: Track learners (name, email) and their courses (title, status: NotStarted/InProgress/Completed, due date). Calculate per-learner summary: % complete and overdue count (status != Completed and due date < today UTC). No auth. Include GIVEN-WHEN-THEN acceptance criteria."

## Clarifications

### Session 2026-12-23

- Q: How should whole-percent completion values be rounded when the result falls exactly
  halfway between integers? → A: Round half away from zero.

### Session 2026-12-24

- Q: What cohort should be used to assess the 95% first-attempt criterion? → A: At least
  20 intended users, with at least 95% succeeding.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Manage Learners (Priority: P1)

An authorized-by-absence-of-auth product user can create and update learner records with a
name and email, review the learner list, and remove learners who should no longer be tracked.

**Why this priority**: Learners are the root entity; course tracking and summaries have no
meaning without them.

**Independent Test**: A user can add a learner, find it in the learner list, update it, and
remove it without needing authentication.

**Acceptance Scenarios**:

1. **Given** no learner with the email `alex@example.com`, **When** a user creates a learner
   with name `Alex` and that email, **Then** the learner appears in the learner list with that
   name and email.
2. **Given** an existing learner named `Alex`, **When** the user changes the name to `Alex Lee`,
   **Then** the learner list displays `Alex Lee`.
3. **Given** an existing learner, **When** the user removes the learner, **Then** the learner
   and its associated courses are no longer available.

---

### User Story 2 - Track Courses (Priority: P1)

A user can associate courses with a learner and maintain each course's title, status, and due
date.

**Why this priority**: Course records provide the progress and due-date data used for summaries.

**Independent Test**: A user can add, edit, and remove courses for one learner.

**Acceptance Scenarios**:

1. **Given** an existing learner, **When** a course is created with title `Project Planning`,
   status `NotStarted`, and a due date, **Then** the course belongs to that learner.
2. **Given** a course in `InProgress`, **When** the user changes it to `Completed`, **Then**
   the course status is `Completed`.
3. **Given** a course, **When** the user removes it, **Then** it is no longer included in that
   learner's course list or summary.

---

### User Story 3 - View Learner Progress (Priority: P1)

A user can view one learner and immediately see the percentage of courses completed and the
number of overdue courses.

**Why this priority**: The summary is the primary decision-support outcome of the tracker.

**Independent Test**: An empty database without a previous initialization record receives
the specified sample data once, and a learner with known course statuses and due dates
produces a summary calculated with today's UTC date.

**Acceptance Scenarios**:

1. **Given** a learner with 4 courses and 2 marked `Completed`, **When** the summary is viewed,
   **Then** `% complete` is `50%`.
2. **Given** a learner with 3 courses due yesterday, today, and tomorrow in UTC, and statuses
   `InProgress`, `Completed`, and `NotStarted`, **When** the summary is viewed, **Then** only
   the incomplete course due yesterday is counted as overdue.
3. **Given** a learner with no courses, **When** the summary is viewed, **Then** `% complete`
   is `0%` and overdue count is `0`.
4. **Given** today's UTC date, **When** a course is due today and is not `Completed`, **Then**
   it is not overdue.
5. **Given** a learner with 8 courses and 1 marked `Completed`, **When** the summary is viewed,
   **Then** `% complete` is `13%` because `12.5%` rounds away from zero.
6. **Given** an empty database with no sample-data initialization record, including a
   previously existing empty database, **When** the application starts, **Then** it contains
   3 learners and 8 courses, all three statuses, at least 2 overdue courses, a course due on
   that day's UTC date, and one learner with no courses.
7. **Given** initialization has completed and a user has changed or deleted sample records,
   **When** the application restarts, **Then** those changes remain and no sample records
   are added again.
8. **Given** a database with existing learner or course records and no initialization
   record, **When** the application starts, **Then** it preserves those records and skips
   sample data permanently, even if those records are later deleted.

### Edge Cases

- A course status MUST be one of `NotStarted`, `InProgress`, or `Completed`.
- A learner name, learner email, and course title MUST NOT be empty after trimming whitespace.
- An email value MUST follow basic email syntax and MUST be unique among learners.
- A due date MUST include a valid calendar date.
- Removing a learner MUST remove only that learner's associated courses.
- The summary MUST use a UTC date and MUST NOT depend on the viewer's local timezone.
- An incomplete course with a due date strictly before today's UTC date MUST be overdue.
- Completed courses MUST never count as overdue, even if their due date is past.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST allow a user to create, view, update, and remove learners.
- **FR-002**: A learner record MUST contain a name and an email address.
- **FR-003**: The system MUST reject empty learner names, empty learner emails, malformed email
  addresses, and duplicate learner emails.
- **FR-004**: The system MUST allow a user to create, view, update, and remove courses.
- **FR-005**: A course record MUST contain a title, one of `NotStarted`, `InProgress`, or
  `Completed`, and a due date.
- **FR-006**: The system MUST associate each course with exactly one learner.
- **FR-007**: The system MUST reject empty course titles and invalid course statuses.
- **FR-008**: The system MUST calculate a learner's `% complete` as the number of `Completed`
  courses divided by the total number of courses, rounded to the nearest whole percentage with
  exact half values rounded away from zero.
- **FR-009**: The system MUST calculate a learner's overdue count as the number of courses whose
  status is not `Completed` and whose due date is strictly before today's UTC date.
- **FR-010**: The system MUST report `0%` complete and an overdue count of `0` for a learner
  with no courses.
- **FR-011**: The system MUST NOT require authentication or user accounts.
- **FR-012**: The system MUST keep learner, course, and summary operations available to all users
  of the application.
- **FR-013**: On a normal application start with no previous initialization record and no
  learner or course records, including for a previously existing empty database, the system
  MUST populate it once with exactly 3 learners and 8 courses spanning all three statuses.
  At initialization, at least 2 courses MUST be overdue, at least 1 course MUST be due on
  the current UTC date, and at least 1 learner MUST have no courses. If user records already
  exist, the system MUST preserve them and record that initialization was skipped. It MUST
  NOT seed again after initialization or a recorded skip, including after records are edited
  or deleted. Failed initialization MUST leave no partial sample data and MUST be reported.

### Key Entities *(include if feature involves data)*

- **Learner**: A person tracked in the application; includes a name and unique email address.
- **Course**: A learning item assigned to one learner; includes a title, status, and due date.
- **Learner Summary**: A derived view for one learner; includes percentage complete and overdue
  count.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user can create a learner and associate at least one course without errors in
  under 2 minutes.
- **SC-002**: For 100% of test cases with known course statuses and UTC due dates, the computed
  `% complete` and overdue count match the specified rules.
- **SC-003**: In an evaluation of at least 20 intended users who have not previously used
  the application, at least 95% complete learner creation, course creation, a course status
  change, and summary retrieval on their first attempt without assistance. Record the
  sample size and success count; for 20 participants at least 19 must succeed.
- **SC-004**: A learner with 1,000 courses returns summary values without incorrect, duplicate,
  or missing course counts.
- **SC-005**: At least 90% of acceptance scenarios are directly verifiable through automated
  tests.

## Assumptions

- The audience is a small learning team or individual coach using a local, unauthenticated
  application.
- Learners and courses are retained until explicitly removed.
- Duplicate email addresses are not allowed because email identifies a learner within this
  mini app.
- Percentage complete uses nearest-whole-percent rounding, with exact half values rounded away
  from zero; no separate decimal precision is required.
- Deleting a learner also deletes the learner's courses.
- Today's date is resolved from the UTC calendar date, not the user's local timezone.
