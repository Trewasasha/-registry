using Testcontainers.PostgreSql;
using Xunit;

namespace Appointment.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Один контейнер PostgreSQL 16 на все тесты коллекции "postgres".
/// Требуется запущенный Docker.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public async Task DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition("postgres")]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>;