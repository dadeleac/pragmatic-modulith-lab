using Microsoft.EntityFrameworkCore;

namespace Academy.Enrollments.Infrastructure.Persistence.ReadModels;

internal sealed class EnrollmentReadDbContext(
    DbContextOptions<EnrollmentReadDbContext> options) : DbContext(options)
{
    internal DbSet<EnrollmentReadModel> Enrollments => Set<EnrollmentReadModel>();

    internal DbSet<LearnerReadModel> Learners => Set<LearnerReadModel>();

    internal DbSet<CourseReadModel> Courses => Set<CourseReadModel>();

    public override int SaveChanges() => ThrowReadOnly<int>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess) => ThrowReadOnly<int>();

    public override Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default) => ThrowReadOnly<Task<int>>();

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default) => ThrowReadOnly<Task<int>>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EnrollmentReadModel>(enrollment =>
        {
            enrollment.ToTable("enrollments", "enrollments", table => table.ExcludeFromMigrations());
            enrollment.HasKey(entity => entity.Id).HasName("pk_enrollments");
            enrollment.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
            enrollment.Property(entity => entity.LearnerId).HasColumnName("learner_id").IsRequired();
            enrollment.Property(entity => entity.CourseId).HasColumnName("course_id").IsRequired();
            enrollment.Property(entity => entity.EnrolledAtUtc)
                .HasColumnName("enrolled_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();
        });

        modelBuilder.Entity<LearnerReadModel>(learner =>
        {
            learner.ToTable("learners", "learners", table => table.ExcludeFromMigrations());
            learner.HasKey(entity => entity.Id).HasName("pk_learners");
            learner.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
            learner.Property(entity => entity.Email).HasColumnName("email").IsRequired();
            learner.Property(entity => entity.Name).HasColumnName("name").IsRequired();
        });

        modelBuilder.Entity<CourseReadModel>(course =>
        {
            course.ToTable("courses", "courses", table => table.ExcludeFromMigrations());
            course.HasKey(entity => entity.Id).HasName("pk_courses");
            course.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
            course.Property(entity => entity.Code).HasColumnName("code").IsRequired();
            course.Property(entity => entity.Title).HasColumnName("title").IsRequired();
        });
    }

    private static T ThrowReadOnly<T>() => throw new NotSupportedException(
        "EnrollmentReadDbContext is read-only and cannot save changes.");
}
