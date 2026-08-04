using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Academy.Database;

public sealed class DatabaseSession(
    NpgsqlConnection connection) : IAsyncDisposable
{
    public const string ConnectionStringName = "academy";

    private readonly NpgsqlConnection connection = connection;
    private readonly HashSet<DbContext> enlistedContexts = [];
    private readonly List<IDbContextTransaction> contextTransactions = [];
    private NpgsqlTransaction? transaction;

    public async Task BeginAsync(CancellationToken cancellationToken)
    {
        if (transaction is not null)
        {
            throw new InvalidOperationException("Nested database transactions are not supported.");
        }

        await connection.OpenAsync(cancellationToken);
        transaction = await connection.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);
    }

    public async Task EnlistAsync(
        DbContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (transaction is null)
        {
            throw new InvalidOperationException("A transaction must be started before enlisting a context.");
        }

        if (!ReferenceEquals(context.Database.GetDbConnection(), connection))
        {
            throw new InvalidOperationException("The DbContext does not use the shared academy connection.");
        }

        if (!enlistedContexts.Add(context))
        {
            return;
        }

        try
        {
            var contextTransaction = await context.Database.UseTransactionAsync(
                    transaction,
                    cancellationToken)
                ?? throw new InvalidOperationException("EF did not create a transaction wrapper.");
            contextTransactions.Add(contextTransaction);
        }
        catch
        {
            enlistedContexts.Remove(context);
            throw;
        }
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        var activeTransaction = RequireTransaction();
        await activeTransaction.CommitAsync(cancellationToken);
        await ClearAsync();
    }

    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        var activeTransaction = RequireTransaction();

        try
        {
            await activeTransaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await ClearAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (transaction is not null)
        {
            try
            {
                await RollbackAsync(CancellationToken.None);
            }
            catch
            {
                await ClearAsync();
            }
        }
    }

    private NpgsqlTransaction RequireTransaction() =>
        transaction ?? throw new InvalidOperationException("No database transaction is active.");

    private async Task ClearAsync()
    {
        foreach (var contextTransaction in contextTransactions)
        {
            await contextTransaction.DisposeAsync();
        }

        contextTransactions.Clear();
        enlistedContexts.Clear();

        if (transaction is not null)
        {
            await transaction.DisposeAsync();
            transaction = null;
        }
    }
}
