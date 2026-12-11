# DbRouter V1 Release Report

## Recommendation

`STATUS: LIVE DATABASE VALIDATION COMPLETE, AWAITING CONSUMER PACKAGE VALIDATION` for Agent 05 technical release readiness.

DbRouter V1 release candidate `1.0.0-rc.2` has passed all automated tests (102/102) including 18 live database smoke tests against SQL Server and PostgreSQL. The project targets .NET 10.0 only and delivers six NuGet packages. Final consumer validation (installing the six generated NuGet packages in a fresh application to verify package dependency resolution) remains before declaring full release readiness.

## Implemented functionality

- Static `DatabaseDefinition<TKey>` snapshots and a synchronous pluggable `IDatabaseDefinitionProvider<TKey>`.
- Strongly typed keys using `TKey : notnull` and the key type's default equality semantics.
- Immutable, concurrency-safe explicit resolution through `IDbRouter<TKey>`.
- Write-once, concurrency-safe selection isolated to a DI scope.
- Explicit-key and selected-key `DbConnection` creation.
- Closed, caller-owned connection semantics with safe failure handling.
- Provider registration without a central provider switch.
- Independently referenceable SQL Server and PostgreSQL providers.
- Microsoft dependency injection integration.
- Optional, provider-neutral EF Core explicit and scoped context integration.
- Startup snapshot validation and secret-safe library exceptions.

## Architecture summary

`DbRouter.Core` owns only definitions, resolution, selection, connection contracts, and safe exceptions. It has no external package dependencies. `DbRouter.DependencyInjection` depends on Core and Microsoft DI abstractions. Concrete ADO.NET providers depend inward on Core/DI. `DbRouter.EntityFrameworkCore` depends inward on Core/DI and EF Core, but no Core or non-EF package depends on it.

Definitions are materialized and validated into an immutable lookup. A scoped selection stores a validated key only within its owning DI scope. The connection factory resolves a definition, finds a provider in an immutable case-insensitive registry, and returns a closed connection. The EF resolver uses the same definition and an immutable provider-options registry to construct either a distinct caller-owned context or one container-owned scoped context.

No runtime component retains `IServiceProvider`; DI factory delegates are used only at the composition boundary. No ambient/static selection state, dynamic refresh path, provider switch, ORM behavior, repository framework, or custom pooling exists.

## Package list and dependency review

| Package | Direct dependency boundary |
| --- | --- |
| `DbRouter.Core` | None |
| `DbRouter.DependencyInjection` | Core; Microsoft DI abstractions |
| `DbRouter.SqlServer` | Core/DI; `Microsoft.Data.SqlClient` 7.0.2 |
| `DbRouter.PostgreSql` | Core/DI; `Npgsql` 10.0.3 |
| `DbRouter.EntityFrameworkCore` | Core/DI; target-matched EF Core |
| `DbRouter` | Metapackage referencing Core, DI, EF Core |

The .NET 10 asset uses EF Core 10.0.12 and Microsoft DI 10.x. The provider packages do not depend on EF Core, and the EF package does not depend on a concrete EF database provider. A NuGet advisory query covering direct and transitive dependencies reported no vulnerable packages in any of the six library projects.

Six `1.0.0-rc.2` NuGet packages build successfully and contain `net10.0` library/XML documentation assets plus the package README.

## Public API review

The public surface is limited to consumer contracts, direct non-DI implementations, composition builders/extensions, concrete provider entry points, and typed failure categories:

- Core definition, provider, router, selection, and connection interfaces are the required cross-package contracts.
- `DatabaseDefinition<TKey>`, `StaticDatabaseDefinitionProvider<TKey>`, `DbRouter<TKey>`, and `DatabaseSelection<TKey>` remain public for applications using custom containers or no DI container.
- DI and provider builders/extensions are public composition APIs. The unnecessary `DbRouterBuilder.Services` escape hatch was removed.
- SQL Server and PostgreSQL connection providers remain public for direct use and custom-container registration.
- `IDbContextResolver<TKey,TContext>` and the EF builder/registration extension form the optional EF consumer surface.
- Public exceptions allow callers to distinguish configuration, lookup, selection, registration, and creation failures without parsing messages.

All generic key APIs use `TKey : notnull`; relevant outputs carry nullable-flow attributes. Each primary public type has its own file. XML documentation is generated for packages. Connection/context ownership is documented on the APIs and in the consumer guides.

Connection strings are never included in library-generated exception messages. `DatabaseDefinition<TKey>.ToString()` redacts all configuration-bearing values. Failures from custom definition providers, provider identifiers, ADO.NET constructors, EF callbacks, and context factories are replaced at trust boundaries without retaining potentially secret-bearing inner exceptions.

## Consumer and concurrency validation

The automated suite validates:

- ADO.NET-style explicit and scoped connection usage without referencing EF Core.
- Dapper-compatible use of the returned ordinary `DbConnection` abstraction without adding Dapper to Core.
- Explicit caller-owned EF contexts.
- Scoped container-owned EF contexts injected into an ordinary repository, including shared tracking/unit-of-work behavior.
- A mixed SQL Server/PostgreSQL definition set without a central switch.
- Concurrent router resolution and connection creation.
- Concurrent reads of a selected key and isolated selections across separate DI scopes.
- Disposal ownership and rejection/disposal of invalid provider results.
- Configuration validation and connection-string secrecy across failure paths.

## Live database smoke tests

The `DbRouter.SmokeTests` project provides 18 integration tests that validate DbRouter functionality against live SQL Server and PostgreSQL databases running in Docker containers. These tests reference the source projects directly (not the packaged NuGet artifacts) and complement the unit tests by verifying end-to-end behavior with actual database providers:

- DbRouter resolution for all database keys (7 databases across 2 providers)
- Provider mapping verification (SQL Server and PostgreSQL)
- Connection factory for explicit and scoped resolution
- SQL Server connection creation and query execution (4 databases)
- PostgreSQL connection creation and query execution (3 databases)
- Scoped selection isolation between DI scopes
- Scoped connection using selected database
- Mixed provider scenarios (SQL Server + PostgreSQL in same scope)

All 18 smoke tests execute live ADO.NET queries against real databases to ensure complete integration. The tests require Docker containers `dbrouter-mssql-test` (SQL Server 2022) and `dbrouter-postgre-test` (PostgreSQL) to be running.

**Note:** These smoke tests use project references and therefore validate library functionality but do not replace the separate consumer package validation gate, which must install the six generated NuGet packages (including the metapackage and EF Core package) in a fresh application to verify package dependency resolution.

## Build and test results

Final Release validation on 2026-12-11, updated with smoke test completion:

| Gate | Result |
| --- | --- |
| Clean solution restore | PASS |
| Release build | PASS, 0 warnings, 0 errors |
| `net10.0` unit tests | PASS, 84 passed, 0 failed, 0 skipped |
| `net10.0` smoke tests (project references) | PASS, 18 passed, 0 failed, 0 skipped |
| NuGet package construction | PASS, six packages |
| Direct/transitive vulnerability query | PASS, none reported |
| Test-host crash fix | PASS, finalization throwing resolved |
| Live database validation | PASS, SQL Server + PostgreSQL connectivity verified |
| Consumer package validation | PENDING, install packages in fresh application |

The library suite contributes 73 tests: 31 Core, 20 DI/connection-factory, 7 provider, and 15 EF Core tests. The metapackage contributes 1 test. The sample application contributes 10 tests. The smoke test suite contributes 18 live database integration tests. Total: 102 tests.

## Performance observations

The small Release harness measures in-process library paths and excludes database network latency. The latest representative run on the validation machine produced:

| Path | .NET 10 |
| --- | ---: |
| Key resolution | 20.89 ns/op |
| Scoped selection lookup | 26.48 ns/op |
| Provider lookup plus `SqlConnection` construction/disposal | 2,989.84 ns/op |

These are indicative stopwatch measurements, not stable cross-machine performance promises. They show no reason to add complexity to the immutable lookup design.

## Framework compatibility

All six library packages target `net10.0` only. The assets restore, compile, test, and pack successfully with target-matched Microsoft dependencies.

## Deferred features

V1 intentionally excludes dynamic refresh, tenant discovery, asynchronous/remote providers, read/write routing, replicas, sharding, region routing, health routing, load balancing, failover, secret management, custom connection pooling, repositories, ORM behavior, migrations, and distributed transactions. The documented V2-V4 roadmap describes possible sequencing only; none of that runtime behavior is present.

## Known limitations

- Definitions are a static in-process snapshot. A custom provider is called when the singleton router is first activated, so applications wanting fail-fast startup should resolve the router during startup validation.
- Validation checks structure and registration, not database reachability or credentials.
- Connections are returned closed. Opening, commands, transactions, and disposal belong to the caller.
- Explicit EF contexts are caller-owned; the one scoped EF context is container-owned and still follows EF Core's normal non-thread-safe rule.
- EF provider configuration callbacks and concrete EF provider packages belong to the consuming application.
- Sanitizing untrusted provider/driver failures intentionally omits their inner exceptions; diagnose detailed driver failures in a controlled environment without logging secrets.
- Repository and package metadata use `https://github.com/sameeranand2711/DbRouter`.

## Sample application status

`CREATE_SAMPLE_APP = true`. A later explicit user instruction authorized `samples/DbRouter.SampleApi`, which demonstrates seven logical databases, heterogeneous ADO.NET providers, scoped selection, and explicit/scoped EF Core usage. Its focused tests require no database server.

The sample branch adds 10 passing .NET 10 integration tests. Whole-solution validation after the live sample update reports 84 passing test executions, zero failures, zero skips, and a Release build with zero warnings/errors. Live validation confirmed all seven configured databases, both concrete providers, mixed-provider access, scoped selection, explicit EF resolution, and scoped EF repository resolution. A direct/transitive advisory query reports no vulnerable package for the sample project.

## Final delivery status

Agent 05 passes. Agent 00 created [PR #2](https://github.com/sameeranand2711/DbRouter/pull/2), [PR #3](https://github.com/sameeranand2711/DbRouter/pull/3), and [PR #6](https://github.com/sameeranand2711/DbRouter/pull/6) targeting `main`; all were merged after human review. PR #6 added comprehensive live database smoke tests and resolved rc.2 release blockers. PR #1 was superseded when GitHub closed it during the release-branch rename.
