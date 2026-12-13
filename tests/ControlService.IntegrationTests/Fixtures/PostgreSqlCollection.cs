namespace ControlService.IntegrationTests.Fixtures;

[CollectionDefinition("PostgreSQL")]
public class PostgreSqlCollection
    : ICollectionFixture<PostgreSqlFixture>
{
}