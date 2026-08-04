using System.Net.Http.Json;
using System.Text.Json;
using Academy.Courses.Contracts;
using Academy.Enrollments.Contracts;
using Academy.Learners.Contracts;

namespace Academy.IntegrationTests;

[Collection(AcademyAppCollection.Name)]
public sealed class EnrollmentsApiTests(AcademyAppFixture fixture)
{
    [Fact]
    public async Task Enroll_creates_and_reads_the_same_dto_and_decrements_capacity()
    {
        var learner = await CreateLearnerAsync();
        var course = await CreateCourseAsync(capacity: 2);

        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = learner.Id, courseId = course.Id },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<EnrollmentDto>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        Assert.Equal($"/api/enrollments/{created.Id}", response.Headers.Location?.AbsolutePath);

        var loaded = await fixture.ApiClient.GetFromJsonAsync<EnrollmentDto>(
            response.Headers.Location,
            TestContext.Current.CancellationToken);
        Assert.Equal(created, loaded);

        var updatedCourse = await fixture.ApiClient.GetFromJsonAsync<CourseDto>(
            $"/api/courses/{course.Id}",
            TestContext.Current.CancellationToken);
        Assert.NotNull(updatedCourse);
        Assert.Equal(1, updatedCourse.AvailableSeats);
    }

    [Fact]
    public async Task Missing_references_and_invalid_request_return_problem_details()
    {
        var learnerMissing = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = Guid.CreateVersion7(), courseId = Guid.CreateVersion7() },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, learnerMissing.StatusCode);
        await AssertProblemAsync(
            learnerMissing,
            "urn:academy:problems:enrollment-learner-not-found");

        var learner = await CreateLearnerAsync();
        var courseMissing = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = learner.Id, courseId = Guid.CreateVersion7() },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, courseMissing.StatusCode);
        await AssertProblemAsync(
            courseMissing,
            "urn:academy:problems:enrollment-course-not-found");

        var invalid = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = Guid.Empty, courseId = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        await AssertProblemAsync(invalid, "urn:academy:problems:enrollment-validation");
    }

    [Fact]
    public async Task Full_course_returns_conflict_and_duplicate_rolls_back_the_seat()
    {
        var learner = await CreateLearnerAsync();
        var course = await CreateCourseAsync(capacity: 1);
        var first = await EnrollAsync(learner.Id, course.Id);
        first.EnsureSuccessStatusCode();

        var afterFirst = await GetCourseAsync(course.Id);
        Assert.Equal(0, afterFirst.AvailableSeats);

        var anotherLearner = await CreateLearnerAsync();
        var full = await EnrollAsync(anotherLearner.Id, course.Id);
        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        await AssertProblemAsync(full, "urn:academy:problems:course-full");
        Assert.Equal(0, (await GetCourseAsync(course.Id)).AvailableSeats);

        var duplicate = await EnrollAsync(learner.Id, course.Id);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await AssertProblemAsync(duplicate, "urn:academy:problems:course-full");
        Assert.Equal(0, (await GetCourseAsync(course.Id)).AvailableSeats);
    }

    [Fact]
    public async Task Duplicate_enrollment_with_available_seats_rolls_back_the_reservation()
    {
        var learner = await CreateLearnerAsync();
        var course = await CreateCourseAsync(capacity: 2);
        (await EnrollAsync(learner.Id, course.Id)).EnsureSuccessStatusCode();

        var duplicate = await EnrollAsync(learner.Id, course.Id);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await AssertProblemAsync(duplicate, "urn:academy:problems:duplicate-enrollment");
        Assert.Equal(1, (await GetCourseAsync(course.Id)).AvailableSeats);
    }

    [Fact]
    public async Task Two_learners_competing_for_the_last_seat_produce_one_success_and_one_conflict()
    {
        var firstLearner = await CreateLearnerAsync();
        var secondLearner = await CreateLearnerAsync();
        var course = await CreateCourseAsync(capacity: 1);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<HttpResponseMessage> EnrollAfterStartAsync(Guid learnerId)
        {
            await start.Task;
            return await EnrollAsync(learnerId, course.Id);
        }

        var first = EnrollAfterStartAsync(firstLearner.Id);
        var second = EnrollAfterStartAsync(secondLearner.Id);
        start.SetResult();
        var responses = await Task.WhenAll(first, second);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).OrderBy(status => status).ToArray());
        Assert.Equal(0, (await GetCourseAsync(course.Id)).AvailableSeats);
        Assert.Equal(1, await CountEnrollmentsForCourseAsync(course.Id));
    }

    [Fact]
    public async Task Concurrent_duplicate_requests_create_one_enrollment_and_restore_the_losing_reservation()
    {
        var learner = await CreateLearnerAsync();
        var course = await CreateCourseAsync(capacity: 2);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<HttpResponseMessage> EnrollAfterStartAsync()
        {
            await start.Task;
            return await EnrollAsync(learner.Id, course.Id);
        }

        var first = EnrollAfterStartAsync();
        var second = EnrollAfterStartAsync();
        start.SetResult();
        var responses = await Task.WhenAll(first, second);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).OrderBy(status => status).ToArray());
        Assert.Equal(1, (await GetCourseAsync(course.Id)).AvailableSeats);
        Assert.Equal(1, await CountEnrollmentsForCourseAsync(course.Id));
    }

    [Fact]
    public async Task Unknown_enrollment_returns_not_found()
    {
        var response = await fixture.ApiClient.GetAsync(
            $"/api/enrollments/{Guid.CreateVersion7()}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemAsync(response, "urn:academy:problems:enrollment-not-found");
    }

    [Fact]
    public async Task Enrollment_schema_has_named_index_and_no_cross_schema_foreign_keys()
    {
        await using var connection = new Npgsql.NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select
                to_regclass('enrollments.enrollments') is not null,
                to_regclass('enrollments.__ef_migrations_history') is not null,
                to_regclass('enrollments.ux_enrollments_learner_id_course_id') is not null,
                not exists (
                    select 1
                    from information_schema.table_constraints
                    where constraint_schema = 'enrollments'
                      and constraint_type = 'FOREIGN KEY');
            """;

        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
        Assert.True(reader.GetBoolean(0));
        Assert.True(reader.GetBoolean(1));
        Assert.True(reader.GetBoolean(2));
        Assert.True(reader.GetBoolean(3));
    }

    private async Task<LearnerDto> CreateLearnerAsync()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = $"{Guid.NewGuid():N}@example.test", name = "Enrollment learner" },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LearnerDto>(
            TestContext.Current.CancellationToken))!;
    }

    private async Task<CourseDto> CreateCourseAsync(int capacity)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new
            {
                code = $"ENR-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
                title = "Enrollment course",
                capacity
            },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CourseDto>(
            TestContext.Current.CancellationToken))!;
    }

    private Task<HttpResponseMessage> EnrollAsync(Guid learnerId, Guid courseId) =>
        fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId, courseId },
            TestContext.Current.CancellationToken);

    private async Task<CourseDto> GetCourseAsync(Guid courseId) =>
        (await fixture.ApiClient.GetFromJsonAsync<CourseDto>(
            $"/api/courses/{courseId}",
            TestContext.Current.CancellationToken))!;

    private async Task<long> CountEnrollmentsForCourseAsync(Guid courseId)
    {
        await using var connection = new Npgsql.NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select count(*)
            from enrollments.enrollments
            where course_id = @courseId;
            """;
        command.Parameters.AddWithValue("courseId", courseId);

        return (long)(await command.ExecuteScalarAsync(
            TestContext.Current.CancellationToken))!;
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        string expectedType)
    {
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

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
