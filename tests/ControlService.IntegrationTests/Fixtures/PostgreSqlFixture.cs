using ControlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace ControlService.IntegrationTests.Fixtures;

public class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:17.12")
            .WithDatabase("drone_delivery_tests")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var context = CreateDbContext();

        await context.Database.MigrateAsync();
    }

    public ControlServiceDbContext CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<ControlServiceDbContext>()
                .UseNpgsql(_container.GetConnectionString())
                .Options;

        return new ControlServiceDbContext(options);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}