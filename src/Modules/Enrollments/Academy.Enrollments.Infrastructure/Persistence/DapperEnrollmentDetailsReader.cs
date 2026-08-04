using Academy.Enrollments.Application.ListEnrollmentDetails;
using Academy.Enrollments.Contracts;
using Dapper;
using Npgsql;

namespace Academy.Enrollments.Infrastructure.Persistence;

internal sealed class DapperEnrollmentDetailsReader(
    NpgsqlDataSource dataSource) : IListEnrollmentDetailsReader
{
    private const string Query = """
        select
            page.id as "Id",
            page.enrolled_at_utc as "EnrolledAtUtc",
            page.learner_id as "LearnerId",
            page.learner_email as "LearnerEmail",
            page.learner_name as "LearnerName",
            page.course_id as "CourseId",
            page.course_code as "CourseCode",
            page.course_title as "CourseTitle",
            totals.total_count as "TotalCount"
        from (
            select count(*)::bigint as total_count
            from enrollments.enrollments as enrollment
            inner join learners.learners as learner on learner.id = enrollment.learner_id
            inner join courses.courses as course on course.id = enrollment.course_id
        ) as totals
        left join lateral (
            select
                enrollment.id,
                enrollment.enrolled_at_utc,
                enrollment.learner_id,
                learner.email as learner_email,
                learner.name as learner_name,
                enrollment.course_id,
                course.code as course_code,
                course.title as course_title
            from enrollments.enrollments as enrollment
            inner join learners.learners as learner on learner.id = enrollment.learner_id
            inner join courses.courses as course on course.id = enrollment.course_id
            order by enrollment.enrolled_at_utc desc, enrollment.id desc
            offset @Offset
            limit @PageSize
        ) as page on true
        order by page.enrolled_at_utc desc nulls last, page.id desc nulls last
        """;

    public async Task<EnrollmentDetailsPage> ReadAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var offset = checked((page - 1) * pageSize);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(
            Query,
            new { Offset = offset, PageSize = pageSize },
            cancellationToken: cancellationToken);
        var rows = (await connection.QueryAsync<DapperEnrollmentDetailsRow>(command)).AsList();
        var totalCount = rows[0].TotalCount;
        var items = rows
            .Where(row => row.Id.HasValue)
            .Select(Map)
            .ToArray();

        return new EnrollmentDetailsPage(items, page, pageSize, totalCount);
    }

    private static EnrollmentDetailsDto Map(DapperEnrollmentDetailsRow row) => new(
        row.Id!.Value,
        ToDateTimeOffset(row.EnrolledAtUtc!.Value),
        row.LearnerId!.Value,
        row.LearnerEmail!,
        row.LearnerName!,
        row.CourseId!.Value,
        row.CourseCode!,
        row.CourseTitle!);

    private static DateTimeOffset ToDateTimeOffset(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            _ => throw new InvalidOperationException(
                "PostgreSQL returned a non-UTC enrollment timestamp.")
        };
        return new DateTimeOffset(utc);
    }
}

internal sealed class DapperEnrollmentDetailsRow
{
    public Guid? Id { get; set; }

    public DateTime? EnrolledAtUtc { get; set; }

    public Guid? LearnerId { get; set; }

    public string? LearnerEmail { get; set; }

    public string? LearnerName { get; set; }

    public Guid? CourseId { get; set; }

    public string? CourseCode { get; set; }

    public string? CourseTitle { get; set; }

    public long TotalCount { get; set; }
}
