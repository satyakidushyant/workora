using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Persistence.Interceptors;
using Workora.Persistence.Repositories;
using Workora.Persistence.Security;
using Workora.Persistence.Seeders;
using Workora.Persistence.Services;

namespace Workora.Persistence;

/// <summary>
/// Provides extension methods for setting up dependency injection for the Persistence layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers Persistence layer services, such as the DbContext and Repositories.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<PublishDomainEventsInterceptor>();
        services.AddScoped<TenantStampingInterceptor>();
        services.AddScoped<UserAccessCacheInterceptor>();
        services.AddScoped<SessionStateCacheInterceptor>();
        services.AddScoped<AuditTrailInterceptor>();

        // Row-level security (L4): opt-in, because the policies only bind a database role that does not own the tables.
        var enableRls = bool.TryParse(configuration["Database:EnableRowLevelSecurity"], out var rls) && rls;
        services.AddSingleton<TenantConnectionInterceptor>();

        // Bank and identity numbers are encrypted (FR-13.3). Without a valid key the API does not start.
        var cipher = FieldEncryptionOptions.ReadCipher(configuration);
        services.AddSingleton(cipher);

        // Domain events are published first, so rows their handlers add are stamped and checked too.
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
                   .UseSnakeCaseNamingConvention()
                   .UseFieldEncryption(cipher)
                   .AddInterceptors(
                       provider.GetRequiredService<PublishDomainEventsInterceptor>(),
                       provider.GetRequiredService<TenantStampingInterceptor>(),
                       provider.GetRequiredService<UserAccessCacheInterceptor>(),
                       provider.GetRequiredService<SessionStateCacheInterceptor>(),
                       provider.GetRequiredService<AuditTrailInterceptor>());
            if (enableRls)
            {
                options.AddInterceptors(provider.GetRequiredService<TenantConnectionInterceptor>());
            }
        });

        services.AddScoped<ITenantSnapshotProvider, TenantSnapshotProvider>();
        services.AddScoped<ISessionStateProvider, SessionStateProvider>();
        services.AddScoped<ISupportAccessAuditor, SupportAccessAuditor>();
        services.AddScoped<IPlanLimitService, PlanLimitService>();
        services.AddScoped<IPayrollRunLock, PayrollRunLock>();
        services.AddScoped<ITenantLifecycleRunner, TenantLifecycleRunner>();
        services.AddScoped<ITenantDirectory, TenantDirectory>();
        services.AddScoped<ITenantDataExporter, TenantDataExporter>();
        services.AddScoped<ITenantDataPurger, TenantDataPurger>();
        services.AddScoped<IPlatformMetricsReader, PlatformMetricsReader>();
        services.AddScoped<ISupportHandoffStore, SupportHandoffStore>();
        services.AddScoped<IEntityIdResolver, EntityIdResolver>();

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());

        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserCompanyAccessRepository, UserCompanyAccessRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<ILoginAuditLogRepository, LoginAuditLogRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IDesignationRepository, DesignationRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IShiftRepository, ShiftRepository>();
        services.AddScoped<IHolidayRepository, HolidayRepository>();
        services.AddScoped<IWeeklyOffPolicyRepository, WeeklyOffPolicyRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
        services.AddScoped<ILeaveBalanceRepository, LeaveBalanceRepository>();
        services.AddScoped<ILeaveEncashmentRepository, LeaveEncashmentRepository>();
        services.AddScoped<ISalaryArrearRepository, SalaryArrearRepository>();
        services.AddScoped<ISavedReportRepository, SavedReportRepository>();
        services.AddScoped<ISalaryStructureRepository, SalaryStructureRepository>();
        services.AddScoped<IPayrollRepository, PayrollRepository>();
        services.AddScoped<ITaxDeclarationRepository, TaxDeclarationRepository>();
        services.AddScoped<IRecruitmentRepository, RecruitmentRepository>();
        services.AddScoped<IPerformanceRepository, PerformanceRepository>();
        services.AddScoped<ITrainingRepository, TrainingRepository>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IPolicyRepository, PolicyRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ISystemSettingRepository, SystemSettingRepository>();
        services.AddScoped<IPlatformSettingRepository, PlatformSettingRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IAuditRecordIds, AuditRecordIds>();
        services.AddScoped<IAuditArchiveRepository, AuditArchiveRepository>();
        services.AddScoped<IReminderRepository, ReminderRepository>();
        services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
        services.AddScoped<ISmsOutboxRepository, SmsOutboxRepository>();
        services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        services.AddScoped<IAttendanceDeviceRepository, AttendanceDeviceRepository>();
        services.AddScoped<IQrPointRepository, QrPointRepository>();
        services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
        services.AddScoped<IMyPeopleReader, MyPeopleReader>();
        services.AddScoped<IPlatformUserRepository, PlatformUserRepository>();
        services.AddScoped<IPlatformBroadcastRepository, PlatformBroadcastRepository>();
        services.AddScoped<IEmailTemplateRepository, EmailTemplateRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IExpenseClaimRepository, ExpenseClaimRepository>();
        services.AddScoped<IFieldVisitRepository, FieldVisitRepository>();
        services.AddScoped<ITaskItemRepository, TaskItemRepository>();
        services.AddScoped<IHelpdeskTicketRepository, HelpdeskTicketRepository>();
        services.AddScoped<IOvertimeRequestRepository, OvertimeRequestRepository>();
        services.AddScoped<IOnboardingRepository, OnboardingRepository>();
        services.AddScoped<IFinancialYearRepository, FinancialYearRepository>();
        services.AddScoped<IPayheadRepository, PayheadRepository>();
        services.AddScoped<ISalaryRevisionRepository, SalaryRevisionRepository>();
        services.AddScoped<IShiftSwapRepository, ShiftSwapRepository>();
        services.AddScoped<IShiftRosterRepository, ShiftRosterRepository>();
        services.AddScoped<IEmployeeExitRepository, EmployeeExitRepository>();
        services.AddScoped<ICompanyMoveRepository, CompanyMoveRepository>();
        services.AddScoped<IOrgChartReader, OrgChartReader>();
        services.AddScoped<IConsolidatedPayrollReader, ConsolidatedPayrollReader>();
        services.AddScoped<IPayrollApprovalRepository, PayrollApprovalRepository>();
        services.AddScoped<IPayslipArchiveReader, PayslipArchiveReader>();
        services.AddScoped<ISignInAlertReader, SignInAlertReader>();

        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
