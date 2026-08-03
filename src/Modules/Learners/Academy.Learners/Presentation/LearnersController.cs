using System.ComponentModel.DataAnnotations;
using Academy.Learners.Application.GetLearnerById;
using Academy.Learners.Application.ListLearners;
using Academy.Learners.Application.RegisterLearner;
using Academy.Learners.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academy.Learners.Presentation;

[ApiController]
[Route("api/learners")]
public sealed class LearnersController(
    RegisterLearnerUseCase registerLearner,
    GetLearnerByIdUseCase getLearnerById,
    ListLearnersUseCase listLearners) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<LearnerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LearnerDto>> Register(
        RegisterLearnerRequest request,
        CancellationToken cancellationToken)
    {
        var learner = await registerLearner.ExecuteAsync(
            new RegisterLearnerCommand(request.Email, request.Name),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = learner.Id }, learner);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<LearnerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LearnerDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await getLearnerById.ExecuteAsync(
            new GetLearnerByIdQuery(id),
            cancellationToken);
    }

    [HttpGet]
    [ProducesResponseType<LearnerPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LearnerPage>> List(
        [FromQuery, Range(ListLearnersQuery.MinimumPage, int.MaxValue)] int page = ListLearnersQuery.DefaultPage,
        [FromQuery, Range(ListLearnersQuery.MinimumPageSize, ListLearnersQuery.MaximumPageSize)] int pageSize = ListLearnersQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        return await listLearners.ExecuteAsync(
            new ListLearnersQuery(page, pageSize),
            cancellationToken);
    }
}
