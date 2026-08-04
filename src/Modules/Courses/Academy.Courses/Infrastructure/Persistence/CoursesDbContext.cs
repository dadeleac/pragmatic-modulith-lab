using Academy.Courses.Domain;
using Microsoft.EntityFrameworkCore;

namespace Academy.Courses.Infrastructure.Persistence;

internal sealed class CoursesDbContext(DbContextOptions<CoursesDbContext> options)
    : DbContext(options)
{
    internal const string SchemaName = "courses";
    internal const string MigrationsHistoryTableName = "__ef_migrations_history";
    internal const string ConnectionStringName = "academy";
    internal const string CourseCodeUniqueIndexName = "ux_courses_code";
    internal const string CapacityPositiveConstraintName = "ck_courses_capacity_positive";
    internal const string AvailableSeatsNonNegativeConstraintName = "ck_courses_available_seats_non_negative";
    internal const string AvailableSeatsWithinCapacityConstraintName = "ck_courses_available_seats_within_capacity";

    internal DbSet<Course> Courses => Set<Course>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<Course>(course =>
        {
            course.ToTable("courses");
            course.HasKey(entity => entity.Id)
                .HasName("pk_courses");

            course.Property(entity => entity.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            course.Property(entity => entity.Code)
                .HasColumnName("code")
                .HasMaxLength(32)
                .IsRequired();

            course.Property(entity => entity.Title)
                .HasColumnName("title")
                .HasMaxLength(200)
                .IsRequired();

            course.Property(entity => entity.Capacity)
                .HasColumnName("capacity")
                .IsRequired();

            course.Property(entity => entity.AvailableSeats)
                .HasColumnName("available_seats")
                .IsRequired();

            course.Property(entity => entity.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            course.HasIndex(entity => entity.Code)
                .IsUnique()
                .HasDatabaseName(CourseCodeUniqueIndexName);

            course.ToTable(
                "courses",
                table => table.HasCheckConstraint(
                    CapacityPositiveConstraintName,
                    "capacity > 0"));

            course.ToTable(
                "courses",
                table => table.HasCheckConstraint(
                    AvailableSeatsNonNegativeConstraintName,
                    "available_seats >= 0"));

            course.ToTable(
                "courses",
                table => table.HasCheckConstraint(
                    AvailableSeatsWithinCapacityConstraintName,
                    "available_seats <= capacity"));
        });
    }
}
