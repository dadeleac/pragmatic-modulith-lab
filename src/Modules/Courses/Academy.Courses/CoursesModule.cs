using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Infrastructure.Persistence;
using Academy.Courses.Presentation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Academy.Courses;

public static class CoursesModule
{
    public static IHostApplicationBuilder AddCoursesModule(
        this IHostApplicationBuilder builder,
        IMvcBuilder mvc)
    {
        builder.AddNpgsqlDbContext<CoursesDbContext>(
            CoursesDbContext.ConnectionStringName,
            configureDbContextOptions: options => options.UseNpgsql(
                npgsql => npgsql.MigrationsHistoryTable(
                    CoursesDbContext.MigrationsHistoryTableName,
                    CoursesDbContext.SchemaName)));

        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddScoped<EfCoursesPersistence>();
        builder.Services.AddScoped<ICreateCoursePersistence>(services =>
            services.GetRequiredService<EfCoursesPersistence>());
        builder.Services.AddScoped<IGetCourseByIdReader>(services =>
            services.GetRequiredService<EfCoursesPersistence>());
        builder.Services.AddScoped<IListCoursesReader>(services =>
            services.GetRequiredService<EfCoursesPersistence>());

        builder.Services.AddScoped<CreateCourseUseCase>();
        builder.Services.AddScoped<GetCourseByIdUseCase>();
        builder.Services.AddScoped<ListCoursesUseCase>();
        builder.Services.AddExceptionHandler<CoursesExceptionHandler>();

        mvc.AddApplicationPart(typeof(CoursesModule).Assembly);
        return builder;
    }
}
