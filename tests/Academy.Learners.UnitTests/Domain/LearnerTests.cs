using Academy.Learners.Domain;

namespace Academy.Learners.UnitTests.Domain;

public sealed class LearnerTests
{
    [Fact]
    public void Register_normalizes_email_name_and_timestamp()
    {
        var id = Guid.CreateVersion7();
        var registeredAt = new DateTimeOffset(2026, 8, 3, 9, 30, 0, TimeSpan.FromHours(2));

        var learner = Learner.Register(
            id,
            "  Ada.Lovelace@Example.COM  ",
            "  Ada  Lovelace  ",
            registeredAt);

        Assert.Equal(id, learner.Id);
        Assert.Equal("ada.lovelace@example.com", learner.Email);
        Assert.Equal("Ada  Lovelace", learner.Name);
        Assert.Equal(registeredAt.ToUniversalTime(), learner.RegisteredAtUtc);
    }

    [Fact]
    public void Register_normalizes_timestamp_to_utc_microsecond_precision()
    {
        var registeredAt = new DateTimeOffset(
            2026,
            8,
            3,
            9,
            30,
            0,
            TimeSpan.FromHours(2)).AddTicks(7);

        var learner = Learner.Register(
            Guid.CreateVersion7(),
            "ada@example.com",
            "Ada Lovelace",
            registeredAt);

        Assert.Equal(registeredAt.ToUniversalTime().AddTicks(-7), learner.RegisteredAtUtc);
    }

    [Theory]
    [InlineData(null, "Ada Lovelace")]
    [InlineData("", "Ada Lovelace")]
    [InlineData("not-an-email", "Ada Lovelace")]
    [InlineData("Ada <ada@example.com>", "Ada Lovelace")]
    [InlineData("ada@example.com", null)]
    [InlineData("ada@example.com", "")]
    [InlineData("ada@example.com", "   ")]
    public void Register_rejects_invalid_values(string? email, string? name)
    {
        Assert.Throws<LearnerValidationException>(() =>
            Learner.Register(Guid.CreateVersion7(), email, name, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Register_rejects_an_email_longer_than_254_characters()
    {
        var email = $"{new string('a', 244)}@example.com";

        Assert.True(email.Length > 254);
        Assert.Throws<LearnerValidationException>(() =>
            Learner.Register(Guid.CreateVersion7(), email, "Ada", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Register_rejects_an_empty_identifier()
    {
        Assert.Throws<LearnerValidationException>(() =>
            Learner.Register(Guid.Empty, "ada@example.com", "Ada", DateTimeOffset.UtcNow));
    }
}
