using Npgsql;
using System.Data;

namespace FootballCoursework.Core.Database;

public class DbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(string? connectionString = null)
    {
        _connectionString = connectionString
            ?? Environment.GetEnvironmentVariable("CONNECTION_STRING")
            ?? "Host=localhost;Port=5433;Database=football_club;Username=admin;Password=password123";
    }

    public IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);
}