using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GroceryShop.Infrastructure.Data;

/// <summary>
/// Provides SQL Server connection instances.
/// </summary>
public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection string is not configured.");
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}

/// <summary>
/// Base repository providing common SP execution helpers.
/// All database access goes through stored procedures — no inline SQL.
/// </summary>
public abstract class BaseRepository
{
    protected readonly IDbConnectionFactory _factory;
    protected readonly ILogger _logger;

    protected BaseRepository(IDbConnectionFactory factory, ILogger logger)
    {
        _factory = factory;
        _logger = logger;
    }

    /// <summary>Execute a stored procedure and return multiple rows.</summary>
    protected async Task<IEnumerable<T>> QuerySpAsync<T>(
        string spName, object? param = null, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<T>(
            new CommandDefinition(spName, param,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
    }

    /// <summary>Execute a stored procedure and return the first row or default.</summary>
    protected async Task<T?> QuerySingleSpAsync<T>(
        string spName, object? param = null, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<T>(
            new CommandDefinition(spName, param,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
    }

    /// <summary>Execute a stored procedure that returns no result set.</summary>
    protected async Task ExecuteSpAsync(
        string spName, object? param = null, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            new CommandDefinition(spName, param,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
    }

    /// <summary>Execute a stored procedure and return a scalar value.</summary>
    protected async Task<T?> ExecuteScalarSpAsync<T>(
        string spName, object? param = null, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<T>(
            new CommandDefinition(spName, param,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
    }

    /// <summary>Execute SP returning multiple result sets via GridReader.</summary>
    protected async Task<SqlMapper.GridReader> QueryMultipleSpAsync(
        string spName, object? param = null, CancellationToken ct = default)
    {
        var conn = _factory.CreateConnection();
        conn.Open();
        return await conn.QueryMultipleAsync(
            new CommandDefinition(spName, param,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
    }
}
