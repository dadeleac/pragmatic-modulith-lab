using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Application.ReserveCourseSeat;
using Academy.Courses.Contracts;
using Academy.Courses.Domain;
using Academy.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academy.Courses.Infrastructure.Persistence;

internal sealed class EfCoursesPersistence :
    ICreateCoursePersistence,
    IGetCourseByIdReader,
    IListCoursesReader,
    IReserveCourseSeatPersistence
{
    private readonly DatabaseSession databaseSession;

    public EfCoursesPersistence(
        CoursesDbContext dbContext,
        DatabaseSession databaseSession)
    {
        this.dbContext = dbContext;
        this.databaseSession = databaseSession;
    }

    private readonly CoursesDbContext dbContext;

    public async Task<bool> TryAddAsync(
        Course course,
        CancellationToken cancellationToken)
    {
        dbContext.Courses.Add(course);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: CoursesDbContext.CourseCodeUniqueIndexName
            })
        {
            dbContext.Entry(course).State = EntityState.Detached;
            return false;
        }
    }

    public Task<CourseDto?> FindAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        return dbContext.Courses
            .AsNoTracking()
            .Where(course => course.Id == courseId)
            .Select(course => new CourseDto(
                course.Id,
                course.Code,
                course.Title,
                course.Capacity,
                course.AvailableSeats,
                course.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<CoursePage> ReadAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Courses.AsNoTracking();
        var offset = checked((page - 1) * pageSize);
        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderBy(course => course.Code)
            .ThenBy(course => course.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(course => new CourseDto(
                course.Id,
                course.Code,
                course.Title,
                course.Capacity,
                course.AvailableSeats,
                course.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new CoursePage(items, page, pageSize, totalCount);
    }

    public async Task<ReserveCourseSeatOutcome> ReserveAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        await databaseSession.EnlistAsync(dbContext, cancellationToken);

        var updated = await dbContext.Courses
            .Where(course => course.Id == courseId && course.AvailableSeats > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    course => course.AvailableSeats,
                    course => course.AvailableSeats - 1),
                cancellationToken);

        if (updated == 1)
        {
            return ReserveCourseSeatOutcome.Reserved;
        }

        var exists = await dbContext.Courses
            .AsNoTracking()
            .AnyAsync(course => course.Id == courseId, cancellationToken);

        return exists
            ? ReserveCourseSeatOutcome.CourseFull
            : ReserveCourseSeatOutcome.CourseNotFound;
    }
}
