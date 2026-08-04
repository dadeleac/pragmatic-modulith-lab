namespace Academy.Courses.Domain;

public sealed class Course
{
    internal const int MinimumCodeLength = 3;
    internal const int MaximumCodeLength = 32;
    internal const int MinimumTitleLength = 3;
    internal const int MaximumTitleLength = 200;
    internal const int MinimumCapacity = 1;

    private Course()
    {
        Code = string.Empty;
        Title = string.Empty;
    }

    private Course(
        Guid id,
        string code,
        string title,
        int capacity,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        Code = code;
        Title = title;
        Capacity = capacity;
        AvailableSeats = capacity;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; }

    public string Title { get; private set; }

    public int Capacity { get; private set; }

    public int AvailableSeats { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Course Create(
        Guid id,
        string? code,
        string? title,
        int capacity,
        DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new CourseValidationException("A course identifier is required.");
        }

        return new Course(
            id,
            NormalizeCode(code),
            NormalizeTitle(title),
            NormalizeCapacity(capacity),
            NormalizeTimestamp(createdAtUtc));
    }

    private static int NormalizeCapacity(int capacity)
    {
        if (capacity < MinimumCapacity)
        {
            throw new CourseValidationException("Course capacity must be at least 1.");
        }

        return capacity;
    }

    private static DateTimeOffset NormalizeTimestamp(DateTimeOffset timestamp)
    {
        var utcTimestamp = timestamp.ToUniversalTime();
        var subMicrosecondTicks = utcTimestamp.Ticks % TimeSpan.TicksPerMicrosecond;

        return utcTimestamp.AddTicks(-subMicrosecondTicks);
    }

    private static string NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new CourseValidationException("Course code is required.");
        }

        var normalized = code.Trim().ToUpperInvariant();

        if (normalized.Length is < MinimumCodeLength or > MaximumCodeLength)
        {
            throw new CourseValidationException("Course code must contain between 3 and 32 characters.");
        }

        if (normalized.Any(character =>
                character is not (>= 'A' and <= 'Z')
                && character is not (>= '0' and <= '9')
                && character != '-'))
        {
            throw new CourseValidationException("Course code may only contain letters, numbers, and hyphens.");
        }

        return normalized;
    }

    private static string NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new CourseValidationException("Course title is required.");
        }

        var normalized = title.Trim();

        if (normalized.Length is < MinimumTitleLength or > MaximumTitleLength)
        {
            throw new CourseValidationException("Course title must contain between 3 and 200 characters.");
        }

        return normalized;
    }
}
