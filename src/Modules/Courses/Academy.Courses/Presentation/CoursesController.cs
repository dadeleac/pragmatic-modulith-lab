using System.ComponentModel.DataAnnotations;
using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academy.Courses.Presentation;

[ApiController]
[Route("api/courses")]
public sealed class CoursesController(
    CreateCourseUseCase createCourse,
    GetCourseByIdUseCase getCourseById,
    ListCoursesUseCase listCourses) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CourseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseDto>> Create(
        CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        var course = await createCourse.ExecuteAsync(
            new CreateCourseCommand(request.Code, request.Title, request.Capacity),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = course.Id }, course);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await getCourseById.ExecuteAsync(
            new GetCourseByIdQuery(id),
            cancellationToken);
    }

    [HttpGet]
    [ProducesResponseType<CoursePage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CoursePage>> List(
        [FromQuery, Range(ListCoursesQuery.MinimumPage, int.MaxValue)] int page = ListCoursesQuery.DefaultPage,
        [FromQuery, Range(ListCoursesQuery.MinimumPageSize, ListCoursesQuery.MaximumPageSize)] int pageSize = ListCoursesQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        return await listCourses.ExecuteAsync(
            new ListCoursesQuery(page, pageSize),
            cancellationToken);
    }
}
