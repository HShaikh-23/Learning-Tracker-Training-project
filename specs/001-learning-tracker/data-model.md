# Phase 1 Data Model: Learning Tracker

## Learner

| Field | Type | Constraints |
|-------|------|-------------|
| id | UUID | Server-generated, immutable primary identifier. |
| name | string | Required; trim surrounding whitespace; not empty afterward. |
| email | string | Required; trim surrounding whitespace; valid email syntax; unique by normalized value. |
| normalizedEmail | string | Internal uniqueness key: trimmed email converted to invariant uppercase; unique index. |

One learner has zero or more courses. Preserve the trimmed email for display. Case-only
or surrounding-whitespace differences do not create a distinct learner; updating a
learner with its own unchanged normalized email is allowed. Duplicate creation or update
returns a conflict. Removing a learner cascades to its courses.

## Course

| Field | Type | Constraints |
|-------|------|-------------|
| id | UUID | Server-generated, immutable primary identifier. |
| learnerId | UUID | Required foreign key to exactly one existing learner. |
| title | string | Required; trim surrounding whitespace; not empty afterward. |
| status | enum | Exactly `NotStarted`, `InProgress`, or `Completed`. |
| dueDate | calendar date | Required valid `YYYY-MM-DD`; interpreted as a UTC calendar date. |

All three statuses can be selected on creation or update; transitions in either
direction are allowed. A course cannot be moved between learners through the course
update operation. A missing learner or course returns not found. Deleting a course
removes it from subsequent summaries.

## Learner summary

Derived on each request; not a persisted entity. Fields: `learnerId`, integer
`percentComplete` from 0 to 100, and non-negative integer `overdueCount`.

- No courses: both values are zero.
- Otherwise: `percentComplete = round(completed × 100 / total)` to the nearest integer,
  with exact halves away from zero.
- Count a course as overdue only when it is not `Completed` and `dueDate` is strictly
  before the current UTC calendar date. A course due today is not overdue.
- Resolve the UTC date once per summary request via an injectable clock, and pass the
  date to framework-independent domain logic. The viewer's timezone has no effect.

## Storage and integrity

Persist calendar dates without shifting them to or from a local timezone; SQLite may
store the ISO date as text. Use a unique normalized-email index, a required course
foreign key and cascading learner deletion. Validate incoming fields on every write;
the database remains the final authority for uniqueness under concurrent requests.
Use migrations and test them against a fresh SQLite database.

## Initial sample data

After migrations, a normal application start with no initialization record seeds an empty
database, including an already-existing empty database. Insert the FR-013 sample data
and a durable completed state in one transaction. If existing learner or course records
are found, preserve them and durably record a skipped state instead. A completed or skipped
state prevents later seeding, even if all user records are deleted. Resolve today's UTC
calendar date once for the sample due dates. Initialization failures roll back and are
surfaced through structured logs; retries remain possible. Design-time migration commands
must not insert sample data or mark initialization complete or skipped.
