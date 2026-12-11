using System.Data.Common;
using DbRouter.Core.Abstractions.Connections;
using DbRouter.Core.Abstractions.Resolvers;
using DbRouter.Core.Abstractions.Scoping;
using DbRouter.DependencyInjection.Extensions;
using DbRouter.SqlServer.Extensions;
using DbRouter.PostgreSql.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DbRouter.SmokeTests;

/// <summary>
/// Smoke tests for DbRouter with live databases.
/// These tests require Docker containers to be running:
/// - dbrouter-mssql-test (SQL Server on port 1433)
/// - dbrouter-postgre-test (PostgreSQL on port 55432)
/// </summary>
public class DbRouterSmokeTests
{
    private const string SqlPassword = "my_test_password@1";
    private const string PgPassword = "my_test_password@1";

    public enum DatabaseKey
    {
        PrimaryDb,
        CustomerDb,
        OrdersDb,
        PaymentsDb,
        InventoryDb,
        ReportingDb,
        AuditDb
    }

    private static IServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddDbRouter<DatabaseKey>(builder =>
        {
            // SQL Server databases
            builder.AddDatabase(DatabaseKey.PrimaryDb, "sqlserver",
                $"Server=localhost;Database=company;User Id=sa;Password={SqlPassword};Encrypt=false;Connect Timeout=5");
            builder.AddDatabase(DatabaseKey.CustomerDb, "sqlserver",
                $"Server=localhost;Database=company_customer;User Id=sa;Password={SqlPassword};Encrypt=false;Connect Timeout=5");
            builder.AddDatabase(DatabaseKey.OrdersDb, "sqlserver",
                $"Server=localhost;Database=company_orders;User Id=sa;Password={SqlPassword};Encrypt=false;Connect Timeout=5");
            builder.AddDatabase(DatabaseKey.ReportingDb, "sqlserver",
                $"Server=localhost;Database=company_reporting;User Id=sa;Password={SqlPassword};Encrypt=false;Connect Timeout=5");

            // PostgreSQL databases
            builder.AddDatabase(DatabaseKey.PaymentsDb, "postgresql",
                $"Host=localhost;Port=55432;Database=operationguard;Username=postgres;Password={PgPassword};Timeout=5");
            builder.AddDatabase(DatabaseKey.InventoryDb, "postgresql",
                $"Host=localhost;Port=55432;Database=operationguard_inventory;Username=postgres;Password={PgPassword};Timeout=5");
            builder.AddDatabase(DatabaseKey.AuditDb, "postgresql",
                $"Host=localhost;Port=55432;Database=operationguard_audit;Username=postgres;Password={PgPassword};Timeout=5");

            builder.AddSqlServer();
            builder.AddPostgreSql();
        });

        return services.BuildServiceProvider();
    }

    [Fact]
    public void DbRouter_Should_Resolve_All_Database_Keys()
    {
        // Arrange
        var provider = CreateServiceProvider();
        var router = provider.GetRequiredService<IDbRouter<DatabaseKey>>();

        // Act & Assert
        foreach (DatabaseKey key in Enum.GetValues<DatabaseKey>())
        {
            var definition = router.Resolve(key);
            Assert.NotNull(definition);
            Assert.NotNull(definition.ProviderId);
            Assert.NotNull(definition.ConnectionString);
        }
    }

    [Theory]
    [InlineData(DatabaseKey.PrimaryDb, "sqlserver")]
    [InlineData(DatabaseKey.CustomerDb, "sqlserver")]
    [InlineData(DatabaseKey.OrdersDb, "sqlserver")]
    [InlineData(DatabaseKey.ReportingDb, "sqlserver")]
    [InlineData(DatabaseKey.PaymentsDb, "postgresql")]
    [InlineData(DatabaseKey.InventoryDb, "postgresql")]
    [InlineData(DatabaseKey.AuditDb, "postgresql")]
    public void DbRouter_Should_Resolve_Correct_Provider(DatabaseKey key, string expectedProvider)
    {
        // Arrange
        var provider = CreateServiceProvider();
        var router = provider.GetRequiredService<IDbRouter<DatabaseKey>>();

        // Act
        var definition = router.Resolve(key);

        // Assert
        Assert.Equal(expectedProvider, definition.ProviderId);
    }

    [Theory]
    [InlineData(DatabaseKey.PrimaryDb)]
    [InlineData(DatabaseKey.CustomerDb)]
    [InlineData(DatabaseKey.OrdersDb)]
    [InlineData(DatabaseKey.ReportingDb)]
    public async Task DbConnectionFactory_Should_Create_SqlServer_Connection(DatabaseKey key)
    {
        // Arrange
        var provider = CreateServiceProvider();
        var factory = provider.GetRequiredService<IDbConnectionFactory<DatabaseKey>>();

        // Act
        await using var connection = factory.Create(key);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal("Microsoft.Data.SqlClient.SqlConnection", connection.GetType().FullName);
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);

        // Verify it can connect
        await connection.OpenAsync();
        Assert.Equal(System.Data.ConnectionState.Open, connection.State);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        var result = await command.ExecuteScalarAsync();
        Assert.Equal(1, Convert.ToInt32(result));
    }

    [Theory]
    [InlineData(DatabaseKey.PaymentsDb)]
    [InlineData(DatabaseKey.InventoryDb)]
    [InlineData(DatabaseKey.AuditDb)]
    public async Task DbConnectionFactory_Should_Create_PostgreSql_Connection(DatabaseKey key)
    {
        // Arrange
        var provider = CreateServiceProvider();
        var factory = provider.GetRequiredService<IDbConnectionFactory<DatabaseKey>>();

        // Act
        await using var connection = factory.Create(key);

        // Assert
        Assert.NotNull(connection);
        Assert.Equal("Npgsql.NpgsqlConnection", connection.GetType().FullName);
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);

        // Verify it can connect
        await connection.OpenAsync();
        Assert.Equal(System.Data.ConnectionState.Open, connection.State);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        var result = await command.ExecuteScalarAsync();
        Assert.Equal(1, Convert.ToInt32(result));
    }

    [Fact]
    public void Scoped_DatabaseSelection_Should_Be_Isolated_Between_Scopes()
    {
        // Arrange
        var provider = CreateServiceProvider();

        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var selection1 = scope1.ServiceProvider.GetRequiredService<IDatabaseSelection<DatabaseKey>>();
        var selection2 = scope2.ServiceProvider.GetRequiredService<IDatabaseSelection<DatabaseKey>>();

        // Act
        selection1.Select(DatabaseKey.PrimaryDb);
        selection2.Select(DatabaseKey.PaymentsDb);

        // Assert
        Assert.True(selection1.HasSelection);
        Assert.Equal(DatabaseKey.PrimaryDb, selection1.SelectedKey);

        Assert.True(selection2.HasSelection);
        Assert.Equal(DatabaseKey.PaymentsDb, selection2.SelectedKey);
    }

    [Fact]
    public async Task Scoped_Connection_Should_Use_Selected_Database()
    {
        // Arrange
        var provider = CreateServiceProvider();

        using var scope = provider.CreateScope();
        var selection = scope.ServiceProvider.GetRequiredService<IDatabaseSelection<DatabaseKey>>();
        var factory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory<DatabaseKey>>();

        // Act
        selection.Select(DatabaseKey.OrdersDb);
        await using var connection = factory.Create();

        // Assert
        Assert.NotNull(connection);
        Assert.Contains("company_orders", connection.ConnectionString);

        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        var result = await command.ExecuteScalarAsync();
        Assert.Equal(1, Convert.ToInt32(result));
    }

    [Fact]
    public async Task Mixed_Providers_Should_Work_In_Same_Scope()
    {
        // Arrange
        var provider = CreateServiceProvider();
        var factory = provider.GetRequiredService<IDbConnectionFactory<DatabaseKey>>();

        // Act - Create connections to both SQL Server and PostgreSQL
        await using var sqlConnection = factory.Create(DatabaseKey.OrdersDb);
        await using var pgConnection = factory.Create(DatabaseKey.PaymentsDb);

        await sqlConnection.OpenAsync();
        await pgConnection.OpenAsync();

        await using var sqlCommand = sqlConnection.CreateCommand();
        sqlCommand.CommandText = "SELECT 1";
        var sqlResult = await sqlCommand.ExecuteScalarAsync();

        await using var pgCommand = pgConnection.CreateCommand();
        pgCommand.CommandText = "SELECT 1";
        var pgResult = await pgCommand.ExecuteScalarAsync();

        // Assert
        Assert.Equal(1, Convert.ToInt32(sqlResult));
        Assert.Equal(1, Convert.ToInt32(pgResult));
    }
}
