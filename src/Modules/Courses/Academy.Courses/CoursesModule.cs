using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Application.ReserveCourseSeat;
using Academy.Courses.Contracts;
using Academy.Courses.Infrastructure.Persistence;
using Academy.Courses.Presentation;
using Academy.Database;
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
        builder.Services.AddDbContext<CoursesDbContext>((services, options) =>
            options.UseNpgsql(
                services.GetRequiredService<Npgsql.NpgsqlConnection>(),
                npgsql => npgsql.MigrationsHistoryTable(
                    CoursesDbContext.MigrationsHistoryTableName,
                    CoursesDbContext.SchemaName)));
        builder.EnrichNpgsqlDbContext<CoursesDbContext>(settings =>
            settings.DisableRetry = true);

        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddScoped<EfCoursesPersistence>();
        builder.Services.AddScoped<ICreateCoursePersistence>(services =>
            services.GetRequiredService<EfCoursesPersistence>());
        builder.Services.AddScoped<IGetCourseByIdReader>(services =>
            services.GetRequiredService<EfCoursesPersistence>());
        builder.Services.AddScoped<IListCoursesReader>(services =>
            services.GetRequiredService<EfCoursesPersistence>());
        builder.Services.AddScoped<IReserveCourseSeatPersistence>(services =>
            services.GetRequiredService<EfCoursesPersistence>());

        builder.Services.AddScoped<CreateCourseUseCase>();
        builder.Services.AddScoped<GetCourseByIdUseCase>();
        builder.Services.AddScoped<ListCoursesUseCase>();
        builder.Services.AddScoped<ReserveCourseSeatUseCase>();
        builder.Services.AddScoped<ICourseSeatReservations>(services =>
            services.GetRequiredService<ReserveCourseSeatUseCase>());
        builder.Services.AddExceptionHandler<CoursesExceptionHandler>();

        mvc.AddApplicationPart(typeof(CoursesModule).Assembly);
        return builder;
    }

}
