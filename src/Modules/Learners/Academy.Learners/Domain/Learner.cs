using System.Net.Mail;

namespace Academy.Learners.Domain;

public sealed class Learner
{
    internal const int MaximumEmailLength = 254;
    internal const int MinimumNameLength = 1;
    internal const int MaximumNameLength = 200;

    private Learner()
    {
        Email = string.Empty;
        Name = string.Empty;
    }

    private Learner(
        Guid id,
        string email,
        string name,
        DateTimeOffset registeredAtUtc)
    {
        Id = id;
        Email = email;
        Name = name;
        RegisteredAtUtc = registeredAtUtc;
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; }

    public string Name { get; private set; }

    public DateTimeOffset RegisteredAtUtc { get; private set; }

    public static Learner Register(
        Guid id,
        string? email,
        string? name,
        DateTimeOffset registeredAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new LearnerValidationException("A learner identifier is required.");
        }

        return new Learner(
            id,
            NormalizeEmail(email),
            NormalizeName(name),
            NormalizeTimestamp(registeredAtUtc));
    }

    private static DateTimeOffset NormalizeTimestamp(DateTimeOffset timestamp)
    {
        var utcTimestamp = timestamp.ToUniversalTime();
        var subMicrosecondTicks = utcTimestamp.Ticks % TimeSpan.TicksPerMicrosecond;

        return utcTimestamp.AddTicks(-subMicrosecondTicks);
    }

    private static string NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new LearnerValidationException("Learner email is required.");
        }

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized.Length > MaximumEmailLength)
        {
            throw new LearnerValidationException("Learner email must contain at most 254 characters.");
        }

        if (!MailAddress.TryCreate(normalized, out var address)
            || !string.Equals(address.Address, normalized, StringComparison.Ordinal))
        {
            throw new LearnerValidationException("Learner email must be a single valid address.");
        }

        return normalized;
    }

    private static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new LearnerValidationException("Learner name is required.");
        }

        var normalized = name.Trim();

        if (normalized.Length is < MinimumNameLength or > MaximumNameLength)
        {
            throw new LearnerValidationException("Learner name must contain between 1 and 200 characters.");
        }

        return normalized;
    }
}
