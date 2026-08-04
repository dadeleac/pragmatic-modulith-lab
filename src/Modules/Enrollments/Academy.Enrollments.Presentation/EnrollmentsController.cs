using System.ComponentModel.DataAnnotations;
using Academy.Enrollments.Application;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Application.GetEnrollmentById;
using Academy.Enrollments.Application.ListEnrollmentDetails;
using Academy.Enrollments.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academy.Enrollments.Presentation;

[ApiController]
[Route("api/enrollments")]
public sealed class EnrollmentsController(
    EnrollLearnerUseCase enrollLearner,
    GetEnrollmentByIdUseCase getEnrollmentById,
    ListEnrollmentDetailsUseCase listEnrollmentDetails) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<EnrollmentDetailsPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<EnrollmentDetailsPage> List(
        [FromQuery, Range(ListEnrollmentDetailsQuery.MinimumPage, int.MaxValue)] int page =
            ListEnrollmentDetailsQuery.DefaultPage,
        [FromQuery, Range(
            ListEnrollmentDetailsQuery.MinimumPageSize,
            ListEnrollmentDetailsQuery.MaximumPageSize)] int pageSize =
            ListEnrollmentDetailsQuery.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        listEnrollmentDetails.ExecuteAsync(
            new ListEnrollmentDetailsQuery(page, pageSize),
            cancellationToken);

    [HttpPost]
    [ProducesResponseType<EnrollmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnrollmentDto>> Enroll(
        EnrollLearnerRequest request,
        CancellationToken cancellationToken)
    {
        var enrollment = await enrollLearner.ExecuteAsync(
            new EnrollLearnerCommand(request.LearnerId, request.CourseId),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = enrollment.Id }, enrollment);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EnrollmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<EnrollmentDto> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        getEnrollmentById.ExecuteAsync(
            new GetEnrollmentByIdQuery(id),
            cancellationToken);
}
