using System.Globalization;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Infrastructure.Tests;

/// <summary>Сирий SQL в обхід EF: щоб побачити, що саме лежить у базі, і щоб підробити запис.</summary>
internal static class Sql
{
    public const string UserDisplayName = $"select display_name from {HomeBudgetDbContext.Schema}.users where id = @id";

    public const string TamperAuditAction = $"update {HomeBudgetDbContext.Schema}.audit_entries set action = 'Deleted' where id = @id";

    /// <summary>
    /// Те саме в обхід тригера: так діяв би адміністратор бази з правами суперкористувача.
    /// Режим replica вимикає звичайні тригери лише для цього сеансу.
    /// </summary>
    public const string TamperAuditActionAsSuperuser =
        "set session_replication_role = replica; " + TamperAuditAction + "; set session_replication_role = origin;";

    public static Task<string> ScalarAsync(this PostgresFixture fixture, string sql, Guid id) => fixture.WithDbAsync(async db =>
    {
        await using var command = await CommandAsync(db, sql, id);
        var value = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    });

    public static Task<int> ExecuteAsync(this PostgresFixture fixture, string sql, Guid id) => fixture.WithDbAsync(async db =>
    {
        await using var command = await CommandAsync(db, sql, id);
        return await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    });

    private static async Task<System.Data.Common.DbCommand> CommandAsync(HomeBudgetDbContext db, string sql, Guid id)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = sql;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "id";
        parameter.Value = id;
        command.Parameters.Add(parameter);
        return command;
    }
}
