using System.Net.Http.Json;
using System.Text.Json;
using Academy.Courses.Contracts;
using Academy.Enrollments.Contracts;
using Academy.Learners.Contracts;

namespace Academy.IntegrationTests;

[Collection(AcademyAppCollection.Name)]
public sealed class EnrollmentDetailsApiTests(AcademyAppFixture fixture)
{
    [Fact]
    public async Task List_enriches_an_enrollment_without_waiting_for_notifications()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var learner = await CreateLearnerAsync(marker);
        var course = await CreateCourseAsync(marker);
        var enrollment = await CreateEnrollmentAsync(learner.Id, course.Id);

        var pages = await ReadAllPagesAsync(pageSize: 7);
        var details = Assert.Single(
            pages.SelectMany(page => page.Items),
            item => item.Id == enrollment.Id);

        Assert.Equal(enrollment.Id, details.Id);
        Assert.Equal(enrollment.LearnerId, details.LearnerId);
        Assert.Equal(enrollment.CourseId, details.CourseId);
        Assert.Equal(enrollment.EnrolledAtUtc, details.EnrolledAtUtc);
        Assert.Equal(learner.Email, details.LearnerEmail);
        Assert.Equal(learner.Name, details.LearnerName);
        Assert.Equal(course.Code, details.CourseCode);
        Assert.Equal(course.Title, details.CourseTitle);
    }

    [Fact]
    public async Task List_is_deterministic_complete_and_paginated_across_shared_data()
    {
        var created = new List<EnrollmentDto>();
        for (var index = 0; index < 9; index++)
        {
            var marker = $"{index}{Guid.NewGuid():N}"[..8];
            var learner = await CreateLearnerAsync(marker);
            var course = await CreateCourseAsync(marker);
            created.Add(await CreateEnrollmentAsync(learner.Id, course.Id));
        }

        var pages = await ReadAllPagesAsync(pageSize: 4);
        Assert.All(pages, page => Assert.Equal(pages[0].TotalCount, page.TotalCount));

        var allItems = pages.SelectMany(page => page.Items).ToArray();
        Assert.Equal(allItems.Length, allItems.Select(item => item.Id).Distinct().Count());
        Assert.All(
            created,
            enrollment => Assert.Single(allItems, item => item.Id == enrollment.Id));

        var expectedOrder = allItems
            .OrderByDescending(item => item.EnrolledAtUtc)
            .ThenByDescending(item => item.Id)
            .Select(item => item.Id);
        Assert.Equal(expectedOrder, allItems.Select(item => item.Id));

        var afterEnd = await fixture.ApiClient.GetFromJsonAsync<EnrollmentDetailsPage>(
            $"/api/enrollments?page={pages.Count + 2}&pageSize=4",
            TestContext.Current.CancellationToken);
        Assert.NotNull(afterEnd);
        Assert.Empty(afterEnd.Items);
        Assert.Equal(pages[0].TotalCount, afterEnd.TotalCount);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task List_rejects_invalid_pagination_with_trace_id(string query)
    {
        var response = await fixture.ApiClient.GetAsync(
            $"/api/enrollments?{query}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemAsync(response, "urn:academy:problems:request-validation");
    }

    [Fact]
    public async Task List_rejects_offset_overflow_with_the_application_problem()
    {
        var response = await fixture.ApiClient.GetAsync(
            $"/api/enrollments?page={int.MaxValue}&pageSize=100",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemAsync(response, "urn:academy:problems:enrollment-validation");
    }

    [Fact]
    public async Task Enrollment_details_ordering_index_exists()
    {
        await using var connection = new Npgsql.NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select to_regclass('enrollments.ix_enrollments_enrolled_at_utc_id') is not null;
            """;

        Assert.True((bool)(await command.ExecuteScalarAsync(
            TestContext.Current.CancellationToken))!);
    }

    [Fact]
    public async Task List_excludes_an_orphaned_enrollment_from_items_and_total()
    {
        var before = await fixture.ApiClient.GetFromJsonAsync<EnrollmentDetailsPage>(
            "/api/enrollments?page=1&pageSize=1",
            TestContext.Current.CancellationToken);
        Assert.NotNull(before);

        var orphanId = Guid.CreateVersion7();
        await using var connection = new Npgsql.NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var insert = connection.CreateCommand();
        insert.CommandText = """
            insert into enrollments.enrollments (id, learner_id, course_id, enrolled_at_utc)
            values (@id, @learnerId, @courseId, @enrolledAtUtc);
            """;
        insert.Parameters.AddWithValue("id", orphanId);
        insert.Parameters.AddWithValue("learnerId", Guid.CreateVersion7());
        insert.Parameters.AddWithValue("courseId", Guid.CreateVersion7());
        insert.Parameters.AddWithValue("enrolledAtUtc", DateTimeOffset.UtcNow);
        await insert.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

        try
        {
            var pages = await ReadAllPagesAsync(pageSize: 7);

            Assert.Equal(before.TotalCount, pages[0].TotalCount);
            Assert.DoesNotContain(
                pages.SelectMany(page => page.Items),
                item => item.Id == orphanId);
        }
        finally
        {
            await using var delete = connection.CreateCommand();
            delete.CommandText = "delete from enrollments.enrollments where id = @id;";
            delete.Parameters.AddWithValue("id", orphanId);
            await delete.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private async Task<LearnerDto> CreateLearnerAsync(string marker)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = $"details-{marker}@example.test", name = $"Learner {marker}" },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LearnerDto>(
            TestContext.Current.CancellationToken))!;
    }

    private async Task<CourseDto> CreateCourseAsync(string marker)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new { code = $"D-{marker}".ToUpperInvariant(), title = $"Course {marker}", capacity = 1 },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CourseDto>(
            TestContext.Current.CancellationToken))!;
    }

    private async Task<EnrollmentDto> CreateEnrollmentAsync(Guid learnerId, Guid courseId)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId, courseId },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EnrollmentDto>(
            TestContext.Current.CancellationToken))!;
    }

    private async Task<IReadOnlyList<EnrollmentDetailsPage>> ReadAllPagesAsync(int pageSize)
    {
        var pages = new List<EnrollmentDetailsPage>();
        for (var pageNumber = 1; ; pageNumber++)
        {
            var page = await fixture.ApiClient.GetFromJsonAsync<EnrollmentDetailsPage>(
                $"/api/enrollments?page={pageNumber}&pageSize={pageSize}",
                TestContext.Current.CancellationToken);
            Assert.NotNull(page);
            pages.Add(page);
            if ((long)pageNumber * pageSize >= page.TotalCount)
            {
                return pages;
            }
        }
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        string expectedType)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        await using var body = await response.Content.ReadAsStreamAsync(
            TestContext.Current.CancellationToken);
        using var problem = await JsonDocument.ParseAsync(
            body,
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(expectedType, problem.RootElement.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            problem.RootElement.GetProperty("traceId").GetString()));
    }
}
