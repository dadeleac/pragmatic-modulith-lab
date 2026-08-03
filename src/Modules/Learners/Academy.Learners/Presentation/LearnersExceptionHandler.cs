using System.Diagnostics;
using Academy.Learners.Application.GetLearnerById;
using Academy.Learners.Application.RegisterLearner;
using Academy.Learners.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academy.Learners.Presentation;

internal sealed class LearnersExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException
            && httpContext.RequestAborted.IsCancellationRequested)
        {
            return false;
        }

        var problem = exception switch
        {
            LearnerValidationException validation => new ProblemDefinition(
                StatusCodes.Status400BadRequest,
                "Learner validation failed",
                "urn:academy:problems:learner-validation",
                validation.Message),
            LearnerNotFoundException notFound => new ProblemDefinition(
                StatusCodes.Status404NotFound,
                "Learner not found",
                "urn:academy:problems:learner-not-found",
                notFound.Message),
            LearnerEmailConflictException conflict => new ProblemDefinition(
                StatusCodes.Status409Conflict,
                "Learner email already exists",
                "urn:academy:problems:learner-email-conflict",
                conflict.Message),
            _ => null
        };

        if (problem is null)
        {
            return false;
        }

        var traceId = Activity.Current?.TraceId.ToString()
            ?? httpContext.TraceIdentifier;

        await Results.Problem(
            statusCode: problem.StatusCode,
            title: problem.Title,
            type: problem.Type,
            detail: problem.Detail,
            instance: httpContext.Request.Path,
            extensions: new Dictionary<string, object?>
            {
                ["traceId"] = traceId
            }).ExecuteAsync(httpContext);

        return true;
    }

    private sealed record ProblemDefinition(
        int StatusCode,
        string Title,
        string Type,
        string Detail);
}
