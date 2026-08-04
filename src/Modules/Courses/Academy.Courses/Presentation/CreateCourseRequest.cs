using System.ComponentModel.DataAnnotations;
using Academy.Courses.Domain;

namespace Academy.Courses.Presentation;

public sealed record CreateCourseRequest(
    [param: Required, StringLength(Course.MaximumCodeLength, MinimumLength = Course.MinimumCodeLength)]
    [param: RegularExpression("^[A-Za-z0-9-]+$")]
    string? Code,
    [param: Required, StringLength(Course.MaximumTitleLength, MinimumLength = Course.MinimumTitleLength)]
    string? Title,
    [param: Range(Course.MinimumCapacity, int.MaxValue)]
    int Capacity);
