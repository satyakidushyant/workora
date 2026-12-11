using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Behaviors;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Expenses.Common;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.Helpdesk.Common;
using Workora.Application.Features.Onboarding.Common;
using Workora.Application.Features.Documents.Common;
using Workora.Application.Features.Policies.Common;
using Workora.Application.Features.Reports.Common;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Application.Features.Training.Common;
using Workora.Application.Features.Recruitment.Common;
using Workora.Application.Features.Overtime.Common;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Tasks.Common;
using Workora.Application.Features.Notifications.Common;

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
        services.AddScoped<IRoleGuard, RoleGuard>();
        services.AddScoped<ICompanyProvisioner, CompanyProvisioner>();
        services.AddScoped<Features.Companies.Common.ICompanyLogoStore, Features.Companies.Common.CompanyLogoStore>();
        services.AddScoped<IPayrollRunBuilder, PayrollRunBuilder>();
        services.AddScoped<IPayrollApprovalLoader, PayrollApprovalLoader>();
        services.AddScoped<IPayrollApprovalNotices, PayrollApprovalNotices>();
        services.AddScoped<ILossOfPayReader, LossOfPayReader>();
        services.AddScoped<Features.Shifts.Common.IEmployeeDaysOff, Features.Shifts.Common.EmployeeDaysOff>();
        services.AddScoped<Features.Shifts.Common.IRosterFiller, Features.Shifts.Common.RosterFiller>();
        services.AddScoped<ILeaveAccrualProcessor, LeaveAccrualProcessor>();
        services.AddScoped<ILeaveYears, LeaveYears>();
        services.AddScoped<Workora.Application.Common.Interfaces.ICompanySettings, Workora.Application.Common.Settings.CompanySettings>();
        services.AddScoped<Workora.Application.Features.AuditLogs.Common.IAuditArchiver, Workora.Application.Features.AuditLogs.Common.AuditArchiver>();
        services.AddScoped<ISelfServiceEmployeeResolver, SelfServiceEmployeeResolver>();
        services.AddScoped<IExpenseReviewerResolver, ExpenseReviewerResolver>();
        services.AddScoped<ICorrectionReviewerResolver, CorrectionReviewerResolver>();
        services.AddScoped<IOvertimeReviewerResolver, OvertimeReviewerResolver>();
        services.AddScoped<ITaskActorResolver, TaskActorResolver>();
        services.AddScoped<IPerformanceActorResolver, PerformanceActorResolver>();
        services.AddScoped<IHelpdeskActorResolver, HelpdeskActorResolver>();
        services.AddScoped<IRecruitmentActorResolver, RecruitmentActorResolver>();
        services.AddScoped<IOnboardingActorResolver, OnboardingActorResolver>();
        services.AddScoped<ITrainingActorResolver, TrainingActorResolver>();
        services.AddScoped<IPolicyActorResolver, PolicyActorResolver>();
        services.AddScoped<IFieldActorResolver, FieldActorResolver>();
        services.AddScoped<IPolicyViewBuilder, PolicyViewBuilder>();
        services.AddScoped<IReportActorResolver, ReportActorResolver>();
        services.AddScoped<IAssistantTools, AssistantTools>();
        services.AddScoped<IReportScopeResolver, ReportScopeResolver>();
        services.AddScoped<IDocumentActorResolver, DocumentActorResolver>();
        services.AddScoped<INotifier, Notifier>();
        services.AddScoped<Features.AuditLogs.Common.ISignInAlerts, Features.AuditLogs.Common.SignInAlerts>();
        services.AddScoped<Features.Emails.Common.IEmailOutbox, Features.Emails.Common.EmailOutbox>();
        services.AddScoped<Features.Emails.Common.IEmailDispatcher, Features.Emails.Common.EmailDispatcher>();
        services.AddScoped<Features.TextMessages.Common.ISmsOutbox, Features.TextMessages.Common.SmsOutbox>();
        services.AddScoped<Features.AttendanceDevices.Common.IPunchProcessor, Features.AttendanceDevices.Common.PunchProcessor>();
        services.AddScoped<Features.Attendance.Common.IPunchCaptureService, Features.Attendance.Common.PunchCaptureService>();
        services.AddScoped<Features.AttendanceDevices.Common.IDeviceGate, Features.AttendanceDevices.Common.DeviceGate>();
        services.AddScoped<Features.QrPoints.Common.IQrPointGate, Features.QrPoints.Common.QrPointGate>();
        services.AddScoped<Features.TextMessages.Common.ISmsDispatcher, Features.TextMessages.Common.SmsDispatcher>();
        services.AddScoped<Common.Interfaces.IEmailService, Features.Emails.Common.QueuedEmailService>();
        services.AddScoped<IReminderSender, ReminderSender>();
        services.AddScoped<Features.Employees.Import.EmployeeImportPlanner>();
        services.AddScoped<ITenantSubscriptionReader, TenantSubscriptionReader>();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(SensitiveDataMaskingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(PayrollRunLockBehavior<,>));
        });

        return services;
    }
}
