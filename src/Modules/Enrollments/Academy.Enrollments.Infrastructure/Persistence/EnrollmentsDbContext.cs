using Academy.Enrollments.Domain;
using Microsoft.EntityFrameworkCore;

namespace Academy.Enrollments.Infrastructure.Persistence;

internal sealed class EnrollmentsDbContext(DbContextOptions<EnrollmentsDbContext> options)
    : DbContext(options)
{
    internal const string SchemaName = "enrollments";
    internal const string MigrationsHistoryTableName = "__ef_migrations_history";
    internal const string ConnectionStringName = "academy";
    internal const string LearnerCourseUniqueIndexName = "ux_enrollments_learner_id_course_id";

    internal DbSet<Enrollment> Enrollments => Set<Enrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<Enrollment>(enrollment =>
        {
            enrollment.ToTable("enrollments");
            enrollment.HasKey(entity => entity.Id)
                .HasName("pk_enrollments");

            enrollment.Property(entity => entity.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            enrollment.Property(entity => entity.LearnerId)
                .HasColumnName("learner_id")
                .IsRequired();

            enrollment.Property(entity => entity.CourseId)
                .HasColumnName("course_id")
                .IsRequired();

            enrollment.Property(entity => entity.EnrolledAtUtc)
                .HasColumnName("enrolled_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            enrollment.HasIndex(entity => new { entity.LearnerId, entity.CourseId })
                .IsUnique()
                .HasDatabaseName(LearnerCourseUniqueIndexName);
        });
    }
}
