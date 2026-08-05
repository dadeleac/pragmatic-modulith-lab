using System.Net.Http.Json;
using System.Text.Json;
using Academy.Courses.Contracts;

namespace Academy.IntegrationTests;

[Collection(AcademyAppCollection.Name)]
public sealed class CoursesApiTests(AcademyAppFixture fixture)
{
    [Fact]
    public async Task Create_get_and_list_complete_the_walking_skeleton()
    {
        var code = UniqueCode("WALK");

        var createResponse = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new { code = code.ToLowerInvariant(), title = "  Pragmatic architecture  ", capacity = 30 },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CourseDto>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(created);
        Assert.Equal(code, created.Code);
        Assert.Equal("Pragmatic architecture", created.Title);
        Assert.Equal($"/api/courses/{created.Id}", createResponse.Headers.Location?.AbsolutePath);

        var loaded = await fixture.ApiClient.GetFromJsonAsync<CourseDto>(
            createResponse.Headers.Location,
            TestContext.Current.CancellationToken);
        Assert.Equal(created, loaded);

        var pages = await ReadAllCoursePagesAsync();
        Assert.Contains(
            pages.SelectMany(page => page.Items),
            course => course.Id == created.Id);
    }

    [Fact]
    public async Task Duplicate_code_returns_problem_details_conflict()
    {
        var code = UniqueCode("DUP");
        var request = new { code, title = "A unique course", capacity = 30 };

        var first = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            request,
            TestContext.Current.CancellationToken);
        first.EnsureSuccessStatusCode();

        var duplicate = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new { code = code.ToLowerInvariant(), title = "Another title", capacity = 30 },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await AssertProblemAsync(
            duplicate,
            "urn:academy:problems:course-code-conflict");
    }

    [Fact]
    public async Task Concurrent_duplicate_creates_allow_only_one_course()
    {
        var code = UniqueCode("RACE");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<HttpResponseMessage> CreateAsync()
        {
            await start.Task;
            return await fixture.ApiClient.PostAsJsonAsync(
                "/api/courses",
                new { code, title = "Concurrent course", capacity = 30 },
                TestContext.Current.CancellationToken);
        }

        var first = CreateAsync();
        var second = CreateAsync();
        start.SetResult();

        var responses = await Task.WhenAll(first, second);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).OrderBy(status => status).ToArray());

        var conflict = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemAsync(conflict, "urn:academy:problems:course-code-conflict");
    }

    [Fact]
    public async Task List_returns_sorted_items_and_pagination_metadata()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var codes = new[] { $"ORD-{suffix}-C", $"ORD-{suffix}-A", $"ORD-{suffix}-B" };

        foreach (var code in codes)
        {
            var response = await fixture.ApiClient.PostAsJsonAsync(
                "/api/courses",
                new { code, title = "Ordering course", capacity = 30 },
                TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        var pages = await ReadAllCoursePagesAsync();
        Assert.Equal(1, pages[0].Page);
        Assert.Equal(20, pages[0].PageSize);
        Assert.True(pages[0].TotalCount >= codes.Length);

        var returnedCodes = pages
            .SelectMany(page => page.Items)
            .Where(course => course.Code.StartsWith($"ORD-{suffix}-", StringComparison.Ordinal))
            .Select(course => course.Code)
            .ToArray();

        Assert.Equal([$"ORD-{suffix}-A", $"ORD-{suffix}-B", $"ORD-{suffix}-C"], returnedCodes);
    }

    [Fact]
    public async Task Invalid_request_returns_problem_details_bad_request()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new { code = "??", title = "No" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemAsync(
            response,
            "urn:academy:problems:request-validation");
    }

    [Fact]
    public async Task Non_positive_capacity_returns_request_validation_problem()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new
            {
                code = UniqueCode("CAP"),
                title = "A valid course title",
                capacity = 0
            },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemAsync(
            response,
            "urn:academy:problems:request-validation");
    }

    [Fact]
    public async Task Unknown_course_returns_problem_details_not_found()
    {
        var response = await fixture.ApiClient.GetAsync(
            $"/api/courses/{Guid.CreateVersion7()}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemAsync(
            response,
            "urn:academy:problems:course-not-found");
    }

    [Fact]
    public async Task Migrations_create_course_capacity_constraints_without_a_permanent_default()
    {
        await using var connection = new Npgsql.NpgsqlConnection(
            fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            select
                to_regclass('courses.courses') is not null,
                to_regclass('courses.__ef_migrations_history') is not null,
                to_regclass('courses.ux_courses_code') is not null,
                exists (select 1 from pg_constraint where conname = 'ck_courses_capacity_positive'),
                exists (select 1 from pg_constraint where conname = 'ck_courses_available_seats_non_negative'),
                exists (select 1 from pg_constraint where conname = 'ck_courses_available_seats_within_capacity'),
                (select is_nullable = 'NO' from information_schema.columns
                    where table_schema = 'courses' and table_name = 'courses' and column_name = 'capacity'),
                (select is_nullable = 'NO' from information_schema.columns
                    where table_schema = 'courses' and table_name = 'courses' and column_name = 'available_seats'),
                (select column_default is null from information_schema.columns
                    where table_schema = 'courses' and table_name = 'courses' and column_name = 'capacity'),
                (select column_default is null from information_schema.columns
                    where table_schema = 'courses' and table_name = 'courses' and column_name = 'available_seats');
            """;

        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
        Assert.True(reader.GetBoolean(0));
        Assert.True(reader.GetBoolean(1));
        Assert.True(reader.GetBoolean(2));
        Assert.True(reader.GetBoolean(3));
        Assert.True(reader.GetBoolean(4));
        Assert.True(reader.GetBoolean(5));
        Assert.True(reader.GetBoolean(6));
        Assert.True(reader.GetBoolean(7));
        Assert.True(reader.GetBoolean(8));
        Assert.True(reader.GetBoolean(9));
    }

    [Fact]
    public async Task Too_large_page_returns_problem_details_bad_request()
    {
        var response = await fixture.ApiClient.GetAsync(
            "/api/courses?page=2147483647&pageSize=100",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemAsync(response, "urn:academy:problems:course-validation");
    }

    [Fact]
    public async Task Development_health_endpoints_are_available()
    {
        var health = await fixture.ApiClient.GetAsync(
            "/health",
            TestContext.Current.CancellationToken);
        var alive = await fixture.ApiClient.GetAsync(
            "/alive",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
    }

    [Fact]
    public async Task Unmatched_route_returns_problem_details()
    {
        var response = await fixture.ApiClient.GetAsync(
            "/api/courses/not-a-guid",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemWithTraceAsync(response);
    }

    [Fact]
    public async Task OpenApi_and_scalar_are_available_in_development()
    {
        var openApi = await fixture.ApiClient.GetAsync(
            "/openapi/v1.json",
            TestContext.Current.CancellationToken);
        var scalar = await fixture.ApiClient.GetAsync(
            "/scalar",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.OK, scalar.StatusCode);
    }

    private static string UniqueCode(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}"[..12].ToUpperInvariant();

    private async Task<IReadOnlyList<CoursePage>> ReadAllCoursePagesAsync()
    {
        const int pageSize = 20;
        var pages = new List<CoursePage>();
        for (var pageNumber = 1; ; pageNumber++)
        {
            var page = await fixture.ApiClient.GetFromJsonAsync<CoursePage>(
                $"/api/courses?page={pageNumber}&pageSize={pageSize}",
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

    private static async Task AssertProblemWithTraceAsync(HttpResponseMessage response)
    {
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        await using var body = await response.Content.ReadAsStreamAsync(
            TestContext.Current.CancellationToken);
        using var problem = await JsonDocument.ParseAsync(
            body,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrWhiteSpace(
            problem.RootElement.GetProperty("traceId").GetString()));
    }
}
