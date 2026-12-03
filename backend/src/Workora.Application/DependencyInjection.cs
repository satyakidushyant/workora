using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using Workora.Application.Common.Behaviors;

namespace Workora.Application;

/// <summary>
/// Provides extension methods for setting up dependency injection for the Application layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers Application layer services, MediatR, AutoMapper, and FluentValidation.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(config => { }, Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddScoped<Workora.Application.Common.Tenancy.IRoleGuard, Workora.Application.Common.Tenancy.RoleGuard>();
        services.AddScoped<Workora.Application.Common.Tenancy.ICompanyProvisioner, Workora.Application.Common.Tenancy.CompanyProvisioner>();
        services.AddScoped<Workora.Application.Features.Payroll.Common.IPayrollRunBuilder, Workora.Application.Features.Payroll.Common.PayrollRunBuilder>();
        services.AddScoped<Workora.Application.Common.ISelfServiceEmployeeResolver, Workora.Application.Common.SelfServiceEmployeeResolver>();
        services.AddScoped<Workora.Application.Features.Expenses.IExpenseReviewerResolver, Workora.Application.Features.Expenses.ExpenseReviewerResolver>();
        services.AddScoped<Workora.Application.Features.Overtime.IOvertimeReviewerResolver, Workora.Application.Features.Overtime.OvertimeReviewerResolver>();
        services.AddScoped<Workora.Application.Features.Tasks.ITaskActorResolver, Workora.Application.Features.Tasks.TaskActorResolver>();
        services.AddScoped<Workora.Application.Features.Performance.IPerformanceActorResolver, Workora.Application.Features.Performance.PerformanceActorResolver>();
        services.AddScoped<Workora.Application.Common.Tenancy.ITenantSubscriptionReader, Workora.Application.Common.Tenancy.TenantSubscriptionReader>();

        services.AddMediatR(cfg => {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(SensitiveDataMaskingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        });

        return services;
    }
}
