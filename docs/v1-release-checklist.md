# DbRouter V1 Release Checklist

## Functionality

- [x] Static definitions work.
- [x] Custom definition providers work.
- [x] Strongly typed keys work.
- [x] Explicit resolution works.
- [x] Scoped resolution works and is isolated.
- [x] `DbConnection` factory returns closed caller-owned connections.
- [x] SQL Server and PostgreSQL providers remain independently referenceable.
- [x] Custom connection providers work.
- [x] EF integration is optional and provider-neutral.
- [x] EF scoped context lifetime and conventional repository injection work.
- [x] EF explicit context resolution and disposal work.

## Quality and security

- [x] Concurrent resolution and connection creation tests pass.
- [x] Concurrent DI scopes retain isolated selections.
- [x] Definition/provider lookups are immutable after initialization.
- [x] Configuration values are redacted from `ToString()` and DbRouter exceptions.
- [x] Potentially secret-bearing custom/third-party exceptions are sanitized.
- [x] Connection state-inspection failures are sanitized and rejected connections are disposed.
- [x] Definition enumeration failures are sanitized before validation.
- [x] No `IServiceProvider` is retained as a runtime service locator.
- [x] Public API was reviewed; unnecessary `DbRouterBuilder.Services` was removed.
- [x] Core has no EF or concrete-provider dependency.
- [x] Non-EF packages do not pull EF Core transitively.
- [x] Provider and EF dependency directions were reviewed.
- [x] V2+ runtime functionality was not implemented.

## Compatibility and delivery

- [x] `net10.0` restore/build/tests pass.
- [x] All six library packages build successfully.
- [x] NuGet package construction succeeds.
- [x] Package dependency graphs were reviewed.
- [x] Local package vulnerability audit completed without a reported vulnerable package.
- [x] Required documentation is complete.
- [x] Sample application created after `CREATE_SAMPLE_APP` was explicitly set to `true`.
- [x] Initial release PR opened against `main` and merged after human review: [PR #2](https://github.com/sameeranand2711/DbRouter/pull/2).
- [x] Follow-up sample-fix PR opened against `main` and merged: [PR #3](https://github.com/sameeranand2711/DbRouter/pull/3).
- [x] Test-host crash from finalization throwing fixed.
- [x] Real SQL Server/PostgreSQL smoke tests completed: 18 integration tests validating live database connectivity.
- [x] Release blockers resolved and smoke tests added: [PR #6](https://github.com/sameeranand2711/DbRouter/pull/6).
- [ ] Final consumer validation: install six NuGet packages in fresh application and verify package dependency resolution.

The sample gate and Agent 05 technical release-readiness gate are complete. PR #2, PR #3, and PR #6 were merged by a human after review. Live database connectivity has been validated via smoke tests; consumer package validation remains pending.
