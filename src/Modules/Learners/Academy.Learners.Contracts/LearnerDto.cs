namespace Academy.Learners.Contracts;

public sealed record LearnerDto(
    Guid Id,
    string Email,
    string Name,
    DateTimeOffset RegisteredAtUtc);
