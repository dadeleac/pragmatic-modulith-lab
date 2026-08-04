using Academy.Enrollments.Infrastructure.Persistence;

namespace Academy.Enrollments.UnitTests.Persistence;

public sealed class EnrollmentNotificationOutboxMessageTests
{
    private static readonly DateTimeOffset Timestamp =
        new DateTimeOffset(2026, 8, 4, 12, 0, 0, TimeSpan.FromHours(2)).AddTicks(7);

    [Fact]
    public void Constructor_normalizes_enrolled_and_next_attempt_timestamps_to_microseconds()
    {
        var message = CreateMessage();

        Assert.Equal(NormalizedTimestamp, message.EnrolledAtUtc);
        Assert.Equal(NormalizedTimestamp, message.NextAttemptAtUtc);
    }

    [Fact]
    public void MarkProcessed_normalizes_timestamp_to_microseconds()
    {
        var message = CreateMessage();

        message.MarkProcessed(Timestamp);

        Assert.Equal(NormalizedTimestamp, message.ProcessedAtUtc);
    }

    [Fact]
    public void MarkFailed_normalizes_next_attempt_timestamp_to_microseconds()
    {
        var message = CreateMessage();

        message.MarkFailed(1, Timestamp, nameof(InvalidOperationException));

        Assert.Equal(NormalizedTimestamp, message.NextAttemptAtUtc);
    }

    private static DateTimeOffset NormalizedTimestamp => Timestamp.ToUniversalTime().AddTicks(-7);

    private static EnrollmentNotificationOutboxMessage CreateMessage() =>
        new(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Timestamp);
}
