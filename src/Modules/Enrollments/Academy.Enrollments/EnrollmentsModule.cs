using Academy.Enrollments.Application;
using Academy.Enrollments.Application.DispatchEnrollmentNotifications;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Application.GetEnrollmentById;
using Academy.Enrollments.Application.ListEnrollmentDetails;
using Academy.Enrollments.Infrastructure;
using Academy.Enrollments.Presentation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Academy.Enrollments;

public static class EnrollmentsModule
{
    public static IHostApplicationBuilder AddEnrollmentsModule(
        this IHostApplicationBuilder builder,
        IMvcBuilder mvc)
    {
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.AddEnrollmentsInfrastructure();
        builder.Services.AddScoped<EnrollLearnerUseCase>();
        builder.Services.AddScoped<GetEnrollmentByIdUseCase>();
        builder.Services.AddScoped<ListEnrollmentDetailsUseCase>();
        builder.Services.AddScoped<DispatchEnrollmentNotificationsUseCase>();
        builder.Services.AddExceptionHandler<EnrollmentsExceptionHandler>();

        mvc.AddApplicationPart(typeof(EnrollmentsController).Assembly);
        return builder;
    }

}
