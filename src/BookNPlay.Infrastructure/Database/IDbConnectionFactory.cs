using Npgsql;

namespace BookNPlay.Infrastructure.Database;

public interface IDbConnectionFactory
{
    Task<NpgsqlConnection> CreateConnectionAsync();
}