# Phase 0 Research: Learning Tracker

## Runtime support

**Decision**: Retain C# 12 / .NET 8, ASP.NET Core 8, and EF Core 8 as explicitly
requested and required by the constitution. Treat the runtime as an accepted planning
risk, not as a supported production platform.

**Rationale**: Microsoft ended support for .NET 8 on 2026-11-10. It no longer receives
security updates. Run the application locally on loopback; a supported-runtime upgrade
and deployment/security review are required before considering public deployment.

**Alternatives considered**: .NET 10 LTS has a longer support window but conflicts with
both the user's current request and the constitution; do not silently substitute it.

Source: [Microsoft .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

## Layer dependencies

**Decision**: Keep the four named layer projects independent of one another, and use
a separate Host executable to connect their ports through adapters. Domain has no
project or framework references. Application services use injected domain and
persistence ports; Host performs type mapping and dependency registration.

**Rationale**: Constitution v2.0.0 requires independent layer projects and explicitly
authorizes a Host that references and composes all four. Domain remains independent of
application frameworks and endpoints contain no business rules. Api-owned ports are
implemented by Host adapters, which invoke Application services.

**Alternatives considered**: Direct inter-layer references violate constitution v2.0.0;
the earlier outward reference chain would also transitively connect Domain to
ASP.NET Core and EF Core.

## Contract and generated client

**Decision**: Maintain one authoritative OpenAPI 3.0 document, implement Minimal API
routes against it, and generate the TypeScript Fetch client from it. Check generated
client compilation under strict TypeScript and run endpoint contract-conformance tests.
Generate the client during setup/build into an untracked generated directory; committed
code must contain neither `any` nor `@ts-ignore` or hand-written untyped fetch wrappers.
If the chosen generator cannot meet the build and contract checks, select a compatible
generator before implementation rather than weakening the checks.

**Rationale**: ASP.NET Core 8 endpoint metadata typically produces OpenAPI from code;
that alone would reverse the constitution's contract-first direction.

**Alternatives considered**: Generate a schema from routes (code-first); hand-write
client wrappers (not a generated client); generate controller stubs (conflicts with
Minimal APIs).

Sources: [ASP.NET Core OpenAPI overview](https://learn.microsoft.com/en-us/previous-versions/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-8.0),
[TypeScript Fetch generator](https://openapi-generator.tech/docs/generators/typescript-fetch/).

## Date, summary, and persistence

**Decision**: Treat a due date as a UTC calendar date, not a local-time instant. Persist
the date without timezone conversion and compare with the current UTC calendar date,
passed into the pure domain summary calculation from an injectable clock.
Calculate completed / total × 100 and round exact halves away from zero; empty gives
0%. Derive summaries on read instead of storing them.

**Rationale**: Calendar dates have no time of day; an injected clock makes midnight,
timezone, and overdue boundaries deterministic. Derivation prevents stale summaries.

**Alternatives considered**: Local browser time (timezone-dependent results); persisting
summary counters (can drift); comparing date-time offsets in SQLite queries (provider
limitations).

Sources: [SQLite type mappings](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/types),
[EF Core SQLite limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations).

## Validation and tests

**Decision**: Validate writes server-side; enforce normalized-email uniqueness in
SQLite as well as application validation. Use deterministic domain unit tests,
WebApplicationFactory endpoint tests using an open SQLite in-memory connection, plus
a separate migration test against a fresh SQLite database. Use React Testing Library
for user journeys and run the constitution's four build/test commands.

**Rationale**: Database constraints prevent races, and an open SQLite connection
preserves the in-memory database for the test lifetime. The migration test covers
behavior a schema-created in-memory test may miss.

**Alternatives considered**: EF in-memory provider (does not exercise SQLite behavior);
client-only validation (can be bypassed); unit tests alone (miss HTTP and persistence).

Source: [EF Core SQLite in-memory testing](https://learn.microsoft.com/en-us/ef/core/testing/testing-without-the-database#sqlite-in-memory).

## Host tooling and integration tests

**Decision**: Use matching EF Core 8 packages and `dotnet-ef` 8.x, with the EF Core
Design package referenced by Host and Infrastructure as the migration target. Register
the context for design-time creation in Host or provide a design-time factory. Test the
Host entry point using `WebApplicationFactory`, exposing its `Program` type to tests.

**Rationale**: EF tooling builds the startup project to create the context, while
integration tests must start the executable that actually composes the layers.

**Alternatives considered**: Running EF tooling with the non-executable Infrastructure
project as startup; testing Api alone without its Host composition.

Sources: [EF CLI target and startup projects](https://learn.microsoft.com/en-us/ef/core/cli/dotnet#target-project-and-startup-project),
[EF design-time context creation](https://learn.microsoft.com/en-us/ef/core/cli/dbcontext-creation),
[ASP.NET Core integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests).
