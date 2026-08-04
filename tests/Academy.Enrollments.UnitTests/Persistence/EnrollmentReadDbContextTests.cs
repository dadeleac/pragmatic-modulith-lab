using Academy.Enrollments.Infrastructure.Persistence.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace Academy.Enrollments.UnitTests.Persistence;

public sealed class EnrollmentReadDbContextTests
{
    [Fact]
    public void SaveChanges_is_blocked()
    {
        using var context = CreateContext();

        var exception = Assert.Throws<NotSupportedException>(() => context.SaveChanges());

        Assert.Contains("read-only", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveChangesAsync_is_blocked()
    {
        await using var context = CreateContext();

        var exception = await Assert.ThrowsAsync<NotSupportedException>(() =>
            context.SaveChangesAsync(TestContext.Current.CancellationToken));

        Assert.Contains("read-only", exception.Message, StringComparison.Ordinal);
    }

    private static EnrollmentReadDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<EnrollmentReadDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .Options;
        return new EnrollmentReadDbContext(options);
    }
}
