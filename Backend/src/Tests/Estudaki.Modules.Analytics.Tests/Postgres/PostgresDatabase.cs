using Estudaki.Modules.Analytics.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Estudaki.Modules.Analytics.Tests.Postgres;

/// <summary>
/// Testes que precisam do Postgres de verdade (fuso no GROUP BY, advisory lock). Rodam só com a
/// variável <c>ESTUDAKI_TEST_POSTGRES</c> apontando para um servidor de testes, por exemplo
/// <c>Host=localhost;Username=postgres;Password=...</c>. Cada classe cria e apaga um banco próprio.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "ESTUDAKI_TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
            Skip = $"Defina {Variable} para rodar os testes contra o Postgres.";
    }
}

public sealed class PostgresDatabase : IAsyncLifetime
{
    private string? _connectionString;

    public string ConnectionString => _connectionString
        ?? throw new InvalidOperationException($"{PostgresFactAttribute.Variable} não definida.");

    public AnalyticsDbContext CreateContext()
        => new(new DbContextOptionsBuilder<AnalyticsDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable);
        if (string.IsNullOrWhiteSpace(server))
            return;

        _connectionString = new NpgsqlConnectionStringBuilder(server)
        {
            Database = $"estudaki_analytics_test_{Guid.NewGuid():N}"
        }.ConnectionString;

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_connectionString is null)
            return;

        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    /// <summary>Apaga os dados entre os testes da mesma classe.</summary>
    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            """TRUNCATE "Analytics"."QuestionAttempts", "Analytics"."QuestionViews", "Analytics"."VisitorSessions", "Analytics"."AnonymousVisitors" """);
    }
}
