using Academy.Enrollments.Domain;

namespace Academy.Enrollments.UnitTests.Domain;

public sealed class EnrollmentTests
{
    [Fact]
    public void Create_rejects_empty_identifiers()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var learnerId = Guid.CreateVersion7();
        var courseId = Guid.CreateVersion7();

        Assert.Throws<EnrollmentValidationException>(() =>
            Enrollment.Create(Guid.Empty, learnerId, courseId, timestamp));
        Assert.Throws<EnrollmentValidationException>(() =>
            Enrollment.Create(Guid.CreateVersion7(), Guid.Empty, courseId, timestamp));
        Assert.Throws<EnrollmentValidationException>(() =>
            Enrollment.Create(Guid.CreateVersion7(), learnerId, Guid.Empty, timestamp));
    }

    [Fact]
    public void Create_uses_uuid_v7_and_normalizes_timestamp_to_utc_microseconds()
    {
        var originalTimestamp = new DateTimeOffset(
            2026,
            8,
            4,
            12,
            30,
            0,
            TimeSpan.FromHours(2)).AddTicks(7);

        var enrollment = Enrollment.Create(
            Guid.CreateVersion7(originalTimestamp),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            originalTimestamp);

        Assert.Equal(7, enrollment.Id.Version);
        Assert.Equal(
            originalTimestamp.ToUniversalTime().AddTicks(-7),
            enrollment.EnrolledAtUtc);
    }
}
