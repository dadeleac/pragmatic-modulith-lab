using Microsoft.EntityFrameworkCore;

namespace Academy.Notifications.Data;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options)
    : DbContext(options)
{
    internal const string SchemaName = "notifications";
    internal const string MigrationsHistoryTableName = "__ef_migrations_history";
    internal const string ConnectionStringName = "academy";
    internal const string SourceMessageUniqueIndexName = "ux_notifications_source_message_id";
    internal const string EnrollmentUniqueIndexName = "ux_notifications_enrollment_id";

    internal DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.Entity<Notification>(notification =>
        {
            notification.ToTable("notifications");
            notification.HasKey(entity => entity.Id).HasName("pk_notifications");
            notification.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
            notification.Property(entity => entity.SourceMessageId).HasColumnName("source_message_id").IsRequired();
            notification.Property(entity => entity.EnrollmentId).HasColumnName("enrollment_id").IsRequired();
            notification.Property(entity => entity.LearnerId).HasColumnName("learner_id").IsRequired();
            notification.Property(entity => entity.CourseId).HasColumnName("course_id").IsRequired();
            notification.Property(entity => entity.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
            notification.HasIndex(entity => entity.SourceMessageId)
                .IsUnique()
                .HasDatabaseName(SourceMessageUniqueIndexName);
            notification.HasIndex(entity => entity.EnrollmentId)
                .IsUnique()
                .HasDatabaseName(EnrollmentUniqueIndexName);
        });
    }
}
