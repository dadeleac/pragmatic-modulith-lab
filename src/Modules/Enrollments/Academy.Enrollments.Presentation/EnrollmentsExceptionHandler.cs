using System.Diagnostics;
using Academy.Enrollments.Application;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Academy.Enrollments.Presentation;

public sealed class EnrollmentsExceptionHandler : IExceptionHandler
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
            EnrollmentApplicationValidationException validation => new ProblemDefinition(
                StatusCodes.Status400BadRequest,
                "Enrollment validation failed",
                "urn:academy:problems:enrollment-validation",
                validation.Message),
            EnrollmentNotFoundException notFound => new ProblemDefinition(
                StatusCodes.Status404NotFound,
                "Enrollment not found",
                "urn:academy:problems:enrollment-not-found",
                notFound.Message),
            EnrollmentLearnerNotFoundException notFound => new ProblemDefinition(
                StatusCodes.Status404NotFound,
                "Learner not found",
                "urn:academy:problems:enrollment-learner-not-found",
                notFound.Message),
            EnrollmentCourseNotFoundException notFound => new ProblemDefinition(
                StatusCodes.Status404NotFound,
                "Course not found",
                "urn:academy:problems:enrollment-course-not-found",
                notFound.Message),
            EnrollmentCourseFullException full => new ProblemDefinition(
                StatusCodes.Status409Conflict,
                "Course is full",
                "urn:academy:problems:course-full",
                full.Message),
            DuplicateEnrollmentException duplicate => new ProblemDefinition(
                StatusCodes.Status409Conflict,
                "Duplicate enrollment",
                "urn:academy:problems:duplicate-enrollment",
                duplicate.Message),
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
