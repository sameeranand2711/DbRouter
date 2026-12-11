# DbRouter

DbRouter is a lightweight .NET abstraction for selecting database targets and creating the appropriate database-access object in applications with multiple database connections.

V1 provides static definitions, strongly typed keys, explicit and scoped selection, provider-neutral `DbConnection` creation, Microsoft dependency injection, SQL Server and PostgreSQL providers, and optional EF Core integration. Packages target `net10.0`.

DbRouter is not an ORM, repository framework, connection pool, migration framework, secret manager, distributed transaction manager, or database monitoring product.

Requires the .NET 10 SDK. Version `1.0.0-rc.2` drops .NET 8 support. The aggregate forwards public component types using their existing namespaces; it does not rename types or provide .NET 8 runtime compatibility.

## Packages

| Package | Purpose |
| --- | --- |
| `DbRouter` | Aggregate of Core, DependencyInjection, and EntityFrameworkCore, with compatibility type forwarders. |
| `DbRouter.Core` | Definitions, resolution, scoped-selection and connection contracts; no external packages. |
| `DbRouter.DependencyInjection` | Microsoft DI registration and provider-neutral connection factory. |
| `DbRouter.SqlServer` | `Microsoft.Data.SqlClient` connection provider. |
| `DbRouter.PostgreSql` | `Npgsql` connection provider. |
| `DbRouter.EntityFrameworkCore` | Optional, provider-neutral EF Core context integration. |

Install `DbRouter` for Core, DI, and EF Core together, or choose individual components. SQL Server and PostgreSQL providers remain separate:

```shell
dotnet add package DbRouter --version 1.0.0-rc.2
```

For individual components:

```shell
dotnet add package DbRouter.DependencyInjection
dotnet add package DbRouter.SqlServer
dotnet add package DbRouter.PostgreSql
```

## Register databases

```csharp
using DbRouter.DependencyInjection.Extensions;
using DbRouter.PostgreSql.Extensions;
using DbRouter.SqlServer.Extensions;

public enum DatabaseKey
{
    Primary,
    Reporting,
}

services.AddDbRouter<DatabaseKey>(builder =>
{
    builder.AddSqlServer(DatabaseKey.Primary, primaryConnectionString);
    builder.AddPostgreSql(DatabaseKey.Reporting, reportingConnectionString);
});
```

Definitions are validated once and resolved from an immutable, concurrency-safe lookup. Provider IDs are case-insensitive. V1 configuration is static; it does not refresh at runtime.

## Create a connection explicitly

```csharp
using System.Data.Common;

await using DbConnection connection = factory.Create(DatabaseKey.Reporting);
await connection.OpenAsync(cancellationToken);
```

Every returned connection is closed and caller-owned. DbRouter never opens, shares, pools, or disposes it for you.

## Use a scoped selection

Select before resolving database-dependent scoped services:

```csharp
selection.Select(DatabaseKey.Primary);

await using DbConnection connection = factory.Create();
await connection.OpenAsync(cancellationToken);
```

Selection is isolated to one DI scope and is write-once. Explicit operations do not mutate it.

## Add optional EF Core support

Install `DbRouter.EntityFrameworkCore` and the EF provider packages selected by the application. DbRouter does not pull SQL Server or PostgreSQL EF providers into the integration package.

```csharp
using DbRouter.EntityFrameworkCore.Extensions;
using DbRouter.PostgreSql.Providers;
using DbRouter.SqlServer.Providers;

services.AddDbRouterEntityFrameworkCore<DatabaseKey, ApplicationDbContext>(
    options => new ApplicationDbContext(options),
    builder =>
    {
        builder.AddProvider(
            SqlServerDbConnectionProvider.Id,
            (options, connectionString) => options.UseSqlServer(connectionString));
        builder.AddProvider(
            PostgreSqlDbConnectionProvider.Id,
            (options, connectionString) => options.UseNpgsql(connectionString));
    });
```

After a key is selected, repositories inject the ordinary scoped context:

```csharp
public sealed class OrderRepository(ApplicationDbContext db)
{
    private readonly ApplicationDbContext _db = db;
}
```

For deliberate cross-database work, inject `IDbContextResolver<DatabaseKey, ApplicationDbContext>` and call `Create(key)`. Explicit contexts are caller-owned; scoped contexts are container-owned.

## Build and test

The .NET 10 SDK is required. Run these commands from the directory containing `DbRouter.sln`:

```shell
dotnet build DbRouter.sln -c Release
dotnet test DbRouter.sln -c Release
```

**The full solution test run requires live SQL Server and PostgreSQL databases.** The solution includes `DbRouter.SmokeTests`, which opens real connections and executes queries through DbRouter. These tests do not create the databases automatically.

The current smoke-test configuration expects the following local services and existing databases:

| Service | Endpoint | Databases |
| --- | --- | --- |
| SQL Server (`dbrouter-mssql-test` Docker container) | `localhost:1433` | `company`, `company_customer`, `company_orders`, `company_reporting` |
| PostgreSQL (`dbrouter-postgre-test` Docker container) | `localhost:55432` | `operationguard`, `operationguard_inventory`, `operationguard_audit` |

The services must accept the credentials configured in [DatabaseConnectivityTests.cs](tests/DbRouter.SmokeTests/DatabaseConnectivityTests.cs). Use disposable development databases for validation.

To run the tests that do not require live database servers:

```shell
dotnet test DbRouter.sln -c Release --filter "FullyQualifiedName!~DbRouter.SmokeTests"
```

To run only the live smoke tests after preparing the databases:

```shell
dotnet test tests/DbRouter.SmokeTests/DbRouter.SmokeTests.csproj -c Release
```

The smoke tests currently cover live ADO.NET access. EF Core live validation is a separate check using the sample API. Building the solution and running the sample's automated tests do not require database servers; exercising its live endpoints does.

## Documentation

- [Getting started](docs/getting-started.md)
- [Concepts](docs/concepts.md)
- [Configuration](docs/configuration.md)
- [DbConnection usage](docs/dbconnection-usage.md)
- [EF Core usage](docs/efcore-usage.md)
- [Lifetime and disposal](docs/lifetime-and-disposal.md)
- [Provider development](docs/provider-development.md)
- [Troubleshooting](docs/troubleshooting.md)
- [Version roadmap](docs/version-roadmap.md)
- [Comprehensive sample API](samples/DbRouter.SampleApi/README.md)

The sample API demonstrates seven live-capable logical databases, a custom static definition provider, concurrent multi-provider probing, explicit/scoped ADO.NET access, and explicit/scoped EF Core access without requiring database servers to compile or test.
