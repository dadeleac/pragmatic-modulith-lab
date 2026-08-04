using Academy.Notifications.Data;

namespace Academy.Notifications.UnitTests.Data;

public sealed class NotificationTests
{
    [Fact]
    public void Constructor_normalizes_created_timestamp_to_microseconds()
    {
        var timestamp = new DateTimeOffset(
            2026,
            8,
            4,
            12,
            0,
            0,
            TimeSpan.FromHours(2)).AddTicks(7);

        var notification = new Notification(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            timestamp);

        Assert.Equal(timestamp.ToUniversalTime().AddTicks(-7), notification.CreatedAtUtc);
    }
}
