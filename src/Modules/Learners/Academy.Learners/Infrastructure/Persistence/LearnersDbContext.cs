using Academy.Learners.Domain;
using Microsoft.EntityFrameworkCore;

namespace Academy.Learners.Infrastructure.Persistence;

internal sealed class LearnersDbContext(DbContextOptions<LearnersDbContext> options)
    : DbContext(options)
{
    internal const string SchemaName = "learners";
    internal const string MigrationsHistoryTableName = "__ef_migrations_history";
    internal const string ConnectionStringName = "academy";
    internal const string LearnerEmailUniqueIndexName = "ux_learners_email";

    internal DbSet<Learner> Learners => Set<Learner>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<Learner>(learner =>
        {
            learner.ToTable("learners");
            learner.HasKey(entity => entity.Id)
                .HasName("pk_learners");

            learner.Property(entity => entity.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            learner.Property(entity => entity.Email)
                .HasColumnName("email")
                .HasMaxLength(Learner.MaximumEmailLength)
                .IsRequired();

            learner.Property(entity => entity.Name)
                .HasColumnName("name")
                .HasMaxLength(Learner.MaximumNameLength)
                .IsRequired();

            learner.Property(entity => entity.RegisteredAtUtc)
                .HasColumnName("registered_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            learner.HasIndex(entity => entity.Email)
                .IsUnique()
                .HasDatabaseName(LearnerEmailUniqueIndexName);
        });
    }
}
