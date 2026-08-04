using Academy.Learners.Application.Directory;
using Academy.Learners.Application.GetLearnerById;
using Academy.Learners.Application.ListLearners;
using Academy.Learners.Application.RegisterLearner;
using Academy.Learners.Contracts;
using Academy.Learners.Infrastructure.Persistence;
using Academy.Learners.Presentation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Academy.Learners;

public static class LearnersModule
{
    public static IHostApplicationBuilder AddLearnersModule(
        this IHostApplicationBuilder builder,
        IMvcBuilder mvc)
    {
        builder.Services.AddDbContext<LearnersDbContext>((services, options) =>
            options.UseNpgsql(
                services.GetRequiredService<Npgsql.NpgsqlConnection>(),
                npgsql => npgsql.MigrationsHistoryTable(
                    LearnersDbContext.MigrationsHistoryTableName,
                    LearnersDbContext.SchemaName)));
        builder.EnrichNpgsqlDbContext<LearnersDbContext>(settings =>
            settings.DisableRetry = true);

        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddScoped<EfLearnersPersistence>();
        builder.Services.AddScoped<IRegisterLearnerPersistence>(services =>
            services.GetRequiredService<EfLearnersPersistence>());
        builder.Services.AddScoped<IGetLearnerByIdReader>(services =>
            services.GetRequiredService<EfLearnersPersistence>());
        builder.Services.AddScoped<IListLearnersReader>(services =>
            services.GetRequiredService<EfLearnersPersistence>());
        builder.Services.AddScoped<ILearnerExistencePersistence>(services =>
            services.GetRequiredService<EfLearnersPersistence>());
        builder.Services.AddScoped<ILearnerDirectory, LearnerDirectory>();

        builder.Services.AddScoped<RegisterLearnerUseCase>();
        builder.Services.AddScoped<GetLearnerByIdUseCase>();
        builder.Services.AddScoped<ListLearnersUseCase>();
        builder.Services.AddExceptionHandler<LearnersExceptionHandler>();

        mvc.AddApplicationPart(typeof(LearnersModule).Assembly);
        return builder;
    }

}
