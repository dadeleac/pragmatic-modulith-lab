namespace Academy.Enrollments.Application;

public interface IEnrollmentTransactionRunner
{
    Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);
}
