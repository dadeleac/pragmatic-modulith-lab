using System.Diagnostics;
using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academy.Courses.Presentation;

internal sealed class CoursesExceptionHandler : IExceptionHandler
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
            CourseValidationException validation => new ProblemDefinition(
                StatusCodes.Status400BadRequest,
                "Course validation failed",
                "urn:academy:problems:course-validation",
                validation.Message),
            CourseNotFoundException notFound => new ProblemDefinition(
                StatusCodes.Status404NotFound,
                "Course not found",
                "urn:academy:problems:course-not-found",
                notFound.Message),
            CourseCodeConflictException conflict => new ProblemDefinition(
                StatusCodes.Status409Conflict,
                "Course code already exists",
                "urn:academy:problems:course-code-conflict",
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
