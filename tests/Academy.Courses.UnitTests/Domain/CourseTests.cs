using Academy.Courses.Domain;

namespace Academy.Courses.UnitTests.Domain;

public sealed class CourseTests
{
    [Fact]
    public void Create_normalizes_code_title_and_timestamp()
    {
        var id = Guid.CreateVersion7();
        var createdAt = new DateTimeOffset(2026, 8, 3, 9, 30, 0, TimeSpan.FromHours(2));

        var course = Course.Create(id, "  net-101  ", "  Pragmatic architecture  ", 30, createdAt);

        Assert.Equal(id, course.Id);
        Assert.Equal("NET-101", course.Code);
        Assert.Equal("Pragmatic architecture", course.Title);
        Assert.Equal(30, course.Capacity);
        Assert.Equal(30, course.AvailableSeats);
        Assert.Equal(createdAt.ToUniversalTime(), course.CreatedAtUtc);
    }

    [Fact]
    public void Create_normalizes_timestamp_to_utc_microsecond_precision()
    {
        var createdAt = new DateTimeOffset(
            2026,
            8,
            3,
            9,
            30,
            0,
            TimeSpan.FromHours(2)).AddTicks(7);

        var course = Course.Create(Guid.CreateVersion7(), "net-101", "A valid title", 30, createdAt);

        Assert.Equal(createdAt.ToUniversalTime().AddTicks(-7), course.CreatedAtUtc);
    }

    [Theory]
    [InlineData(null, "A valid title")]
    [InlineData("", "A valid title")]
    [InlineData("AB", "A valid title")]
    [InlineData("NOT VALID", "A valid title")]
    [InlineData("VALID", null)]
    [InlineData("VALID", "AB")]
    public void Create_rejects_invalid_values(string? code, string? title)
    {
        Assert.Throws<CourseValidationException>(() =>
            Course.Create(Guid.CreateVersion7(), code, title, 30, DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_rejects_non_positive_capacity(int capacity)
    {
        Assert.Throws<CourseValidationException>(() =>
            Course.Create(Guid.CreateVersion7(), "NET-101", "A valid title", capacity, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Create_rejects_an_empty_identifier()
    {
        Assert.Throws<CourseValidationException>(() =>
            Course.Create(Guid.Empty, "NET-101", "A valid title", 30, DateTimeOffset.UtcNow));
    }
}
