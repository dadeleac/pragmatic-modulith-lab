using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Academy.Courses.Contracts;
using Academy.Enrollments.Contracts;
using Academy.Learners.Contracts;
using Academy.Notifications.Contracts;
using Academy.Notifications.Data;
using Academy.Notifications.Services;
using Microsoft.EntityFrameworkCore;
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
    public async Task Different_messages_for_the_same_enrollment_are_idempotent()
    {
        var enrollmentId = Guid.CreateVersion7();
        var learnerId = Guid.CreateVersion7();
        var courseId = Guid.CreateVersion7();
        var enrolledAtUtc = DateTimeOffset.UtcNow;
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseNpgsql(fixture.DatabaseConnectionString)
            .Options;

        var firstMessage = new EnrollmentNotificationMessage(
            Guid.CreateVersion7(),
            enrollmentId,
            learnerId,
            courseId,
            enrolledAtUtc);
        var secondMessage = firstMessage with { MessageId = Guid.CreateVersion7() };

        await using var firstContext = new NotificationsDbContext(options);
        var firstService = new NotificationService(
            new NotificationRepository(firstContext),
            new StubTimeProvider(enrolledAtUtc));
        var firstOutcome = await firstService.DeliverAsync(
            firstMessage,
            TestContext.Current.CancellationToken);

        await using var secondContext = new NotificationsDbContext(options);
        var secondService = new NotificationService(
            new NotificationRepository(secondContext),
            new StubTimeProvider(enrolledAtUtc));
        var secondOutcome = await secondService.DeliverAsync(
            secondMessage,
            TestContext.Current.CancellationToken);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, firstOutcome);
        Assert.Equal(NotificationDeliveryOutcome.AlreadyDelivered, secondOutcome);
        Assert.Equal(1, await CountNotificationsAsync(enrollmentId));
    }

    [Fact]
    public async Task Failed_insert_does_not_contaminate_the_next_delivery_in_the_same_scope()
    {
        await EventuallyAsync(AllOutboxMessagesAreProcessedAsync);
        var now = DateTimeOffset.UtcNow;
        var failedEnrollmentId = Guid.CreateVersion7();
        var nextEnrollmentId = Guid.CreateVersion7();
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseNpgsql(fixture.DatabaseConnectionString)
            .Options;
        await using var context = new NotificationsDbContext(options);
        var service = new NotificationService(
            new NotificationRepository(context),
            new StubTimeProvider(now));

        var failedMessage = new EnrollmentNotificationMessage(
            Guid.CreateVersion7(),
            failedEnrollmentId,
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            now);
        var nextMessage = new EnrollmentNotificationMessage(
            Guid.CreateVersion7(),
            nextEnrollmentId,
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            now);

        await RenameNotificationsTableAsync(makeUnavailable: true);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                service.DeliverAsync(failedMessage, TestContext.Current.CancellationToken));
        }
        finally
        {
            await RenameNotificationsTableAsync(makeUnavailable: false);
        }

        var outcome = await service.DeliverAsync(
            nextMessage,
            TestContext.Current.CancellationToken);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, outcome);
        Assert.Equal(0, await CountNotificationsAsync(failedEnrollmentId));
        Assert.Equal(1, await CountNotificationsAsync(nextEnrollmentId));
    }

    [Fact]
    public async Task Full_course_does_not_create_another_outbox_message()
    {
        var course = await CreateCourseAsync(capacity: 1);
        var admittedLearner = await CreateLearnerAsync();
        var rejectedLearner = await CreateLearnerAsync();
        var enrollment = await EnrollAsync(admittedLearner.Id, course.Id);

        var rejected = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = rejectedLearner.Id, courseId = course.Id },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        await EventuallyAsync(() => IsOutboxProcessedAsync(enrollment.Id));
        Assert.Equal(1, await CountEnrollmentsForCourseAsync(course.Id));
        Assert.Equal(1, await CountOutboxMessagesForCourseAsync(course.Id));
        Assert.Equal(1, await CountNotificationsForCourseAsync(course.Id));
    }

    [Fact]
    public async Task Duplicate_enrollment_does_not_create_another_outbox_message()
    {
        var course = await CreateCourseAsync();
        var learner = await CreateLearnerAsync();
        var enrollment = await EnrollAsync(learner.Id, course.Id);

        var duplicate = await fixture.ApiClient.PostAsJsonAsync(
            "/api/enrollments",
            new { learnerId = learner.Id, courseId = course.Id },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        await EventuallyAsync(() => IsOutboxProcessedAsync(enrollment.Id));
        Assert.Equal(1, await CountEnrollmentsForCourseAsync(course.Id));
        Assert.Equal(1, await CountOutboxMessagesForCourseAsync(course.Id));
        Assert.Equal(1, await CountNotificationsForCourseAsync(course.Id));
    }

    [Fact]
    public async Task Competing_for_the_last_seat_creates_one_enrollment_outbox_and_notification()
    {
        var course = await CreateCourseAsync(capacity: 1);
        var firstLearner = await CreateLearnerAsync();
        var secondLearner = await CreateLearnerAsync();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<HttpResponseMessage> EnrollWhenStartedAsync(Guid learnerId)
        {
            await start.Task;
            return await fixture.ApiClient.PostAsJsonAsync(
                "/api/enrollments",
                new { learnerId, courseId = course.Id },
                TestContext.Current.CancellationToken);
        }

        var requests = new[]
        {
            EnrollWhenStartedAsync(firstLearner.Id),
            EnrollWhenStartedAsync(secondLearner.Id)
        };
        start.SetResult();
        var responses = await Task.WhenAll(requests);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await EventuallyAsync(async () => await CountNotificationsForCourseAsync(course.Id) == 1);
        Assert.Equal(1, await CountEnrollmentsForCourseAsync(course.Id));
        Assert.Equal(1, await CountOutboxMessagesForCourseAsync(course.Id));
        Assert.Equal(1, await CountNotificationsForCourseAsync(course.Id));
    }

    [Fact]
    public async Task Delivery_failure_persists_retry_state_in_postgresql()
    {
        await EventuallyAsync(AllOutboxMessagesAreProcessedAsync);
        var course = await CreateCourseAsync();
        var learner = await CreateLearnerAsync();
        EnrollmentDto? enrollment = null;

        await RenameNotificationsTableAsync(makeUnavailable: true);
        try
        {
            enrollment = await EnrollAsync(learner.Id, course.Id);
            var failure = await EventuallyAsync(async () =>
            {
                var state = await ReadOutboxFailureAsync(enrollment.Id);
                return state?.AttemptCount > 0 ? state : null;
            });

            Assert.Equal(1, failure.AttemptCount);
            Assert.True(failure.NextAttemptAtUtc > failure.EnrolledAtUtc);
            Assert.Equal(nameof(DbUpdateException), failure.LastError);
            Assert.Null(failure.ProcessedAtUtc);
        }
        finally
        {
            await RenameNotificationsTableAsync(makeUnavailable: false);
        }

        await EventuallyAsync(() => IsOutboxProcessedAsync(enrollment.Id));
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
                to_regclass('notifications.ux_notifications_enrollment_id') is not null,
                to_regclass('enrollments.enrollment_notification_outbox') is not null,
                exists (select 1 from pg_constraint where conname = 'pk_enrollment_notification_outbox'),
                exists (select 1 from pg_constraint where conname = 'ck_enrollment_notification_outbox_attempt_count'),
                exists (select 1 from pg_constraint where conname = 'uq_enrollment_notification_outbox_enrollment_id');
            """;

        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
        Assert.All(Enumerable.Range(0, 8), index => Assert.True(reader.GetBoolean(index)));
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

    private async Task<CourseDto> CreateCourseAsync(int capacity = 2)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/courses",
            new
            {
                code = $"NOT-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
                title = "Notification course",
                capacity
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

    private Task<long> CountEnrollmentsForCourseAsync(Guid courseId) =>
        ScalarAsync<long>(
            "select count(*) from enrollments.enrollments where course_id = @id",
            courseId);

    private Task<long> CountOutboxMessagesForCourseAsync(Guid courseId) =>
        ScalarAsync<long>(
            "select count(*) from enrollments.enrollment_notification_outbox where course_id = @id",
            courseId);

    private Task<long> CountNotificationsForCourseAsync(Guid courseId) =>
        ScalarAsync<long>(
            "select count(*) from notifications.notifications where course_id = @id",
            courseId);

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

    private async Task<bool> AllOutboxMessagesAreProcessedAsync()
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select not exists (
                select 1
                from enrollments.enrollment_notification_outbox
                where processed_at_utc is null);
            """;
        return (bool)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task RenameNotificationsTableAsync(bool makeUnavailable)
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = makeUnavailable
            ? "alter table notifications.notifications rename to notifications_unavailable;"
            : "alter table notifications.notifications_unavailable rename to notifications;";
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task<OutboxFailure?> ReadOutboxFailureAsync(Guid enrollmentId)
    {
        await using var connection = new NpgsqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select attempt_count,
                   next_attempt_at_utc,
                   last_error,
                   processed_at_utc,
                   enrolled_at_utc
            from enrollments.enrollment_notification_outbox
            where enrollment_id = @id;
            """;
        command.Parameters.AddWithValue("id", enrollmentId);
        await using var reader = await command.ExecuteReaderAsync(
            TestContext.Current.CancellationToken);
        if (!await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            return null;
        }

        return new OutboxFailure(
            reader.GetInt32(0),
            new DateTimeOffset(reader.GetDateTime(1)),
            reader.IsDBNull(2) ? null : reader.GetString(2),
            reader.IsDBNull(3) ? null : new DateTimeOffset(reader.GetDateTime(3)),
            new DateTimeOffset(reader.GetDateTime(4)));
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

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed record OutboxFailure(
        int AttemptCount,
        DateTimeOffset NextAttemptAtUtc,
        string? LastError,
        DateTimeOffset? ProcessedAtUtc,
        DateTimeOffset EnrolledAtUtc);
}
