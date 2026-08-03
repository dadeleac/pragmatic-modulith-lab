using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Contracts;
using Academy.Courses.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academy.Courses.Infrastructure.Persistence;

internal sealed class EfCoursesPersistence(CoursesDbContext dbContext) :
    ICreateCoursePersistence,
    IGetCourseByIdReader,
    IListCoursesReader
{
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
                course.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new CoursePage(items, page, pageSize, totalCount);
    }
}
