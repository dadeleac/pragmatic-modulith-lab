using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Academy.Courses.Contracts;
using Academy.Enrollments.Contracts;
using Academy.Learners.Contracts;
using Academy.Notifications.Contracts;
using Npgsql;

namespace Academy.IntegrationTests;

[Collection(AcademyAppCollection.Name)]
public sealed class NotificationsApiTests(AcademyAppFixture fixture)
{
    [Fact]
    public async Task Enrollment_commits_outbox_and_notification_appears_eventually()
    {
        var learner = await CreateLearnerAsync();
        var course = await CreateCourseAsync();

        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = learner.Id, courseId = course.Id },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var enrollment = await response.Content.ReadFromJsonAsync<EnrollmentDto>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(enrollment);
        Assert.Equal(1, await CountOutboxMessagesAsync(enrollment.Id));

        var notification = await EventuallyAsync(async () =>
        {
            var get = await fixture.ApiClient.GetAsync(
                $"/api/notifications/enrollments/{enrollment.Id}",
                TestContext.Current.CancellationToken);
            return get.StatusCode == HttpStatusCode.OK
                ? await get.Content.ReadFromJsonAsync<NotificationDto>(
                    TestContext.Current.CancellationToken)
                : null;
        });

        Assert.Equal(enrollment.Id, notification.EnrollmentId);
        Assert.Equal(enrollment.LearnerId, notification.LearnerId);
        Assert.Equal(enrollment.CourseId, notification.CourseId);
        Assert.Equal(enrollment.EnrolledAtUtc, await ReadOutboxTimestampAsync(enrollment.Id));
        Assert.True(await IsOutboxProcessedAsync(enrollment.Id));
    }

    [Fact]
    public async Task Reprocessing_a_delivered_message_is_idempotent()
    {
        var learner = await CreateLearnerAsync();
        var course = await CreateCourseAsync();
        var enrollment = await EnrollAsync(learner.Id, course.Id);

        await EventuallyAsync(() => IsOutboxProcessedAsync(enrollment.Id));
        await ResetOutboxAsync(enrollment.Id);
        await EventuallyAsync(() => IsOutboxProcessedAsync(enrollment.Id));

        Assert.Equal(1, await CountNotificationsAsync(enrollment.Id));
    }

    [Fact]
    public async Task Unknown_notification_returns_problem_details_with_trace_id()
    {
        var response = await fixture.ApiClient.GetAsync(
            $"/api/notifications/enrollments/{Guid.CreateVersion7()}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var body = await response.Content.ReadAsStreamAsync(
            TestContext.Current.CancellationToken);
        using var problem = await JsonDocument.ParseAsync(
            body,
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(
            "urn:academy:problems:notification-not-found",
            problem.RootElement.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            problem.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Rejected_enrollments_do_not_create_outbox_messages()
    {
        var before = await CountAllOutboxMessagesAsync();
        var missingLearner = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = Guid.CreateVersion7(), courseId = Guid.CreateVersion7() },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, missingLearner.StatusCode);

        var learner = await CreateLearnerAsync();
        var missingCourse = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = learner.Id, courseId = Guid.CreateVersion7() },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, missingCourse.StatusCode);
        Assert.Equal(before, await CountAllOutboxMessagesAsync());
    }

    [Fact]
    public async Task Notification_and_outbox_storage_have_owned_schema_objects()
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select
                to_regclass('notifications.notifications') is not null,
                to_regclass('notifications.__ef_migrations_history') is not null,
                to_regclass('notifications.ux_notifications_source_message_id') is not null,
                to_regclass('enrollments.enrollment_notification_outbox') is not null,
                exists (select 1 from pg_constraint where conname = 'pk_enrollment_notification_outbox'),
                exists (select 1 from pg_constraint where conname = 'ck_enrollment_notification_outbox_attempt_count'),
                exists (select 1 from pg_constraint where conname = 'uq_enrollment_notification_outbox_enrollment_id');
            """;

        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
        Assert.All(Enumerable.Range(0, 7), index => Assert.True(reader.GetBoolean(index)));
    }

    private async Task<EnrollmentDto> EnrollAsync(Guid learnerId, Guid courseId)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId, courseId },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EnrollmentDto>(
            TestContext.Current.CancellationToken))!;
    }

    private async Task<LearnerDto> CreateLearnerAsync()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/learners",
            new { email = $"{Guid.NewGuid():N}@example.test", name = "Notification learner" },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LearnerDto>(
            TestContext.Current.CancellationToken))!;
    }

    private async Task<CourseDto> CreateCourseAsync()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new
            {
                code = $"NOT-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
                title = "Notification course",
                capacity = 2
            },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CourseDto>(
            TestContext.Current.CancellationToken))!;
    }

    private Task<long> CountOutboxMessagesAsync(Guid enrollmentId) =>
        ScalarAsync<long>(
            "select count(*) from enrollments.enrollment_notification_outbox where enrollment_id = @id",
            enrollmentId);

    private async Task<long> CountAllOutboxMessagesAsync()
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "select count(*) from enrollments.enrollment_notification_outbox";
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private Task<long> CountNotificationsAsync(Guid enrollmentId) =>
        ScalarAsync<long>(
            "select count(*) from notifications.notifications where enrollment_id = @id",
            enrollmentId);

    private async Task<DateTimeOffset> ReadOutboxTimestampAsync(Guid enrollmentId)
    {
        var timestamp = await ScalarAsync<DateTime>(
            "select enrolled_at_utc from enrollments.enrollment_notification_outbox where enrollment_id = @id",
            enrollmentId);
        return new DateTimeOffset(timestamp);
    }

    private async Task<bool> IsOutboxProcessedAsync(Guid enrollmentId) =>
        await ScalarAsync<bool>(
            "select processed_at_utc is not null from enrollments.enrollment_notification_outbox where enrollment_id = @id",
            enrollmentId);

    private async Task ResetOutboxAsync(Guid enrollmentId)
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            update enrollments.enrollment_notification_outbox
            set processed_at_utc = null, next_attempt_at_utc = '-infinity'
            where enrollment_id = @id;
            """;
        command.Parameters.AddWithValue("id", enrollmentId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
    }

    private async Task<T> ScalarAsync<T>(string sql, Guid enrollmentId)
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("id", enrollmentId);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private static async Task<T> EventuallyAsync<T>(Func<Task<T?>> probe)
        where T : class
    {
        var timeout = Stopwatch.StartNew();
        while (timeout.Elapsed < TimeSpan.FromSeconds(10))
        {
            var value = await probe();
            if (value is not null)
            {
                return value;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The expected eventual result did not appear within 10 seconds.");
    }

    private static async Task EventuallyAsync(Func<Task<bool>> probe)
    {
        var timeout = Stopwatch.StartNew();
        while (timeout.Elapsed < TimeSpan.FromSeconds(10))
        {
            if (await probe())
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The expected eventual condition was not met within 10 seconds.");
    }
}
