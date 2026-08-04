using System.Net.Http.Json;
using System.Text.Json;
using Academy.Learners.Contracts;

namespace Academy.IntegrationTests;

[Collection(AcademyAppCollection.Name)]
public sealed class LearnersApiTests(AcademyAppFixture fixture)
{
    [Fact]
    public async Task Register_get_and_list_complete_the_second_module_flow()
    {
        var email = UniqueEmail("walk");

        var registerResponse = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = $"  {email.ToUpperInvariant()}  ", name = "  Ada  Lovelace  " },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var registered = await registerResponse.Content.ReadFromJsonAsync<LearnerDto>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(registered);
        Assert.Equal(email, registered.Email);
        Assert.Equal("Ada  Lovelace", registered.Name);
        Assert.Equal($"/api/learners/{registered.Id}", registerResponse.Headers.Location?.AbsolutePath);

        var loaded = await fixture.ApiClient.GetFromJsonAsync<LearnerDto>(
            registerResponse.Headers.Location,
            TestContext.Current.CancellationToken);
        Assert.Equal(registered, loaded);

        var pages = await ReadAllLearnerPagesAsync();
        Assert.Contains(
            pages.SelectMany(page => page.Items),
            learner => learner.Id == registered.Id);
    }

    [Fact]
    public async Task Register_validates_length_after_trimming()
    {
        var email = $"{new string('a', 64)}@{new string('b', 63)}.{new string('c', 63)}.{new string('d', 61)}";
        var name = new string('n', 200);
        Assert.Equal(254, email.Length);
        Assert.Equal(200, name.Length);

        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = $"  {email}  ", name = $"  {name}  " },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var registered = await response.Content.ReadFromJsonAsync<LearnerDto>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(registered);
        Assert.Equal(email, registered.Email);
        Assert.Equal(name, registered.Name);
    }

    [Fact]
    public async Task Duplicate_normalized_email_returns_problem_details_conflict()
    {
        var email = UniqueEmail("duplicate");

        var first = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email, name = "Ada Lovelace" },
            TestContext.Current.CancellationToken);
        first.EnsureSuccessStatusCode();

        var duplicate = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = email.ToUpperInvariant(), name = "Another learner" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await AssertProblemAsync(
            duplicate,
            "urn:academy:problems:learner-email-conflict");
    }

    [Fact]
    public async Task Concurrent_duplicate_registrations_allow_only_one_learner()
    {
        var email = UniqueEmail("race");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<HttpResponseMessage> RegisterAsync(string candidate)
        {
            await start.Task;
            return await fixture.ApiClient.PostAsJsonAsync(
                "/api/learners",
                new { email = candidate, name = "Concurrent learner" },
                TestContext.Current.CancellationToken);
        }

        var first = RegisterAsync(email);
        var second = RegisterAsync(email.ToUpperInvariant());
        start.SetResult();

        var responses = await Task.WhenAll(first, second);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).OrderBy(status => status).ToArray());

        var conflict = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemAsync(conflict, "urn:academy:problems:learner-email-conflict");
    }

    [Fact]
    public async Task List_returns_sorted_items_and_pagination_metadata()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var emails = new[]
        {
            $"order-{marker}-c@example.test",
            $"order-{marker}-a@example.test",
            $"order-{marker}-b@example.test"
        };

        foreach (var email in emails)
        {
            var response = await fixture.ApiClient.PostAsJsonAsync(
                "/api/learners",
                new { email, name = "Ordering learner" },
                TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        var pages = await ReadAllLearnerPagesAsync();
        Assert.Equal(1, pages[0].Page);
        Assert.Equal(20, pages[0].PageSize);
        Assert.True(pages[0].TotalCount >= emails.Length);

        var returnedEmails = pages
            .SelectMany(page => page.Items)
            .Where(learner => learner.Email.StartsWith($"order-{marker}-", StringComparison.Ordinal))
            .Select(learner => learner.Email)
            .ToArray();

        Assert.Equal(
            [
                $"order-{marker}-a@example.test",
                $"order-{marker}-b@example.test",
                $"order-{marker}-c@example.test"
            ],
            returnedEmails);
    }

    [Fact]
    public async Task Invalid_request_returns_problem_details_bad_request()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = "not-an-email", name = "" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemAsync(response, "urn:academy:problems:request-validation");
    }

    [Fact]
    public async Task Unknown_learner_returns_problem_details_not_found()
    {
        var response = await fixture.ApiClient.GetAsync(
            $"/api/learners/{Guid.CreateVersion7()}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemAsync(response, "urn:academy:problems:learner-not-found");
    }

    [Fact]
    public async Task Migrations_create_the_module_schema_table_and_history_before_api_is_healthy()
    {
        await using var connection = new Npgsql.NpgsqlConnection(
            fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            select
                to_regclass('learners.learners') is not null,
                to_regclass('learners.__ef_migrations_history') is not null,
                to_regclass('learners.ux_learners_email') is not null;
            """;

        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
        Assert.True(reader.GetBoolean(0));
        Assert.True(reader.GetBoolean(1));
        Assert.True(reader.GetBoolean(2));
    }

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@example.test";

    private async Task<IReadOnlyList<LearnerPage>> ReadAllLearnerPagesAsync()
    {
        const int pageSize = 20;
        var pages = new List<LearnerPage>();
        for (var pageNumber = 1; ; pageNumber++)
        {
            var page = await fixture.ApiClient.GetFromJsonAsync<LearnerPage>(
                $"/api/learners?page={pageNumber}&pageSize={pageSize}",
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
}
