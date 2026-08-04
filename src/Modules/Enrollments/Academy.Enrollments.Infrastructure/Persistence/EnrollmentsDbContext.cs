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
    internal const string OutboxEnrollmentUniqueConstraintName = "uq_enrollment_notification_outbox_enrollment_id";
    internal const string EnrollmentDetailsReadIndexName = "ix_enrollments_enrolled_at_utc_id";

    internal DbSet<Enrollment> Enrollments => Set<Enrollment>();
    internal DbSet<EnrollmentNotificationOutboxMessage> EnrollmentNotificationOutbox =>
        Set<EnrollmentNotificationOutboxMessage>();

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
            enrollment.HasIndex(entity => new { entity.EnrolledAtUtc, entity.Id })
                .HasDatabaseName(EnrollmentDetailsReadIndexName);
        });

        modelBuilder.Entity<EnrollmentNotificationOutboxMessage>(message =>
        {
            message.ToTable("enrollment_notification_outbox", table =>
                table.HasCheckConstraint("ck_enrollment_notification_outbox_attempt_count", "attempt_count >= 0"));
            message.HasKey(entity => entity.MessageId)
                .HasName("pk_enrollment_notification_outbox");
            message.Property(entity => entity.MessageId).HasColumnName("message_id").ValueGeneratedNever();
            message.Property(entity => entity.EnrollmentId).HasColumnName("enrollment_id").IsRequired();
            message.Property(entity => entity.LearnerId).HasColumnName("learner_id").IsRequired();
            message.Property(entity => entity.CourseId).HasColumnName("course_id").IsRequired();
            message.Property(entity => entity.EnrolledAtUtc)
                .HasColumnName("enrolled_at_utc").HasColumnType("timestamp with time zone").IsRequired();
            message.Property(entity => entity.AttemptCount).HasColumnName("attempt_count").IsRequired();
            message.Property(entity => entity.NextAttemptAtUtc)
                .HasColumnName("next_attempt_at_utc").HasColumnType("timestamp with time zone").IsRequired();
            message.Property(entity => entity.ProcessedAtUtc)
                .HasColumnName("processed_at_utc").HasColumnType("timestamp with time zone");
            message.Property(entity => entity.LastError).HasColumnName("last_error").HasMaxLength(256);
            message.HasAlternateKey(entity => entity.EnrollmentId)
                .HasName(OutboxEnrollmentUniqueConstraintName);
            message.HasIndex(entity => new { entity.ProcessedAtUtc, entity.NextAttemptAtUtc })
                .HasDatabaseName("ix_enrollment_notification_outbox_pending");
        });
    }
}
