using Academy.Database;
using Academy.Enrollments.Application;

namespace Academy.Enrollments.Infrastructure;

internal sealed class EnrollmentTransactionRunner(
    DatabaseSession databaseSession) : IEnrollmentTransactionRunner
{
    public async Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await databaseSession.BeginAsync(cancellationToken);

        try
        {
            var result = await operation(cancellationToken);
            await databaseSession.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await databaseSession.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
