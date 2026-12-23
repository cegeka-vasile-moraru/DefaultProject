using Npgsql;

namespace Csiusa.Operations.Infra.DAL;

// A real exception from Postgres that reads no table.
internal static class FailingQuery
{
    public static async Task RunAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var divideByZero = new NpgsqlCommand("SELECT 1 / 0", connection);
        await divideByZero.ExecuteNonQueryAsync(cancellationToken);
    }
}
