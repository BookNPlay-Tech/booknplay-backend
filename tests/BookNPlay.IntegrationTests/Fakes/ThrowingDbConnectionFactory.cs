using BookNPlay.Infrastructure.Database;
using Npgsql;

namespace BookNPlay.IntegrationTests.Fakes;

public sealed class ThrowingDbConnectionFactory : IDbConnectionFactory
{
    public Task<NpgsqlConnection> CreateConnectionAsync()
    {
        throw new InvalidOperationException("Database unavailable.");
    }
}
