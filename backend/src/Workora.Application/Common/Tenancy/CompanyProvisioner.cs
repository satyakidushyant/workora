using Workora.Application.Features.Payheads.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Seeds the default masters of a new company (MultiTenancy_Architecture.md §9.2 step 4): the tenant's current
/// financial year (if missing), the General shift, default leave types, the national holidays of this year and the usual payheads.
/// The company must already be saved (it needs an id). Every row is stamped with <paramref name="tenantId"/>
/// explicitly, so this also works in the platform scope used by organization registration.
/// </summary>
public sealed class CompanyProvisioner : ICompanyProvisioner
{
    private static readonly (string Code, string Name, decimal Quota, bool AllowNegative)[] DefaultLeaveTypes =
    {
        ("CL", "Casual Leave", 12m, false),
        ("SL", "Sick Leave", 12m, false),
        ("EL", "Earned Leave", 15m, false),
        ("LOP", "Loss of Pay", 0m, true)
    };

    private static readonly (int Month, int Day, string Name)[] NationalHolidays =
    {
        (1, 26, "Republic Day"),
        (8, 15, "Independence Day"),
        (10, 2, "Gandhi Jayanti")
    };

    private readonly IGenericRepository<FinancialYear> _financialYears;
    private readonly IGenericRepository<Shift> _shifts;
    private readonly IGenericRepository<LeaveType> _leaveTypes;
    private readonly IGenericRepository<Holiday> _holidays;
    private readonly IGenericRepository<Payhead> _payheads;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompanyProvisioner"/> class.
    /// </summary>
    public CompanyProvisioner(
        IGenericRepository<FinancialYear> financialYears,
        IGenericRepository<Shift> shifts,
        IGenericRepository<LeaveType> leaveTypes,
        IGenericRepository<Holiday> holidays,
        IGenericRepository<Payhead> payheads)
    {
        _financialYears = financialYears;
        _shifts = shifts;
        _leaveTypes = leaveTypes;
        _holidays = holidays;
        _payheads = payheads;
    }

    /// <summary>
    /// Adds the default masters for <paramref name="company"/> (not saved; the caller saves).
    /// </summary>
    /// <param name="company">The saved company.</param>
    /// <param name="tenantId">The company's tenant.</param>
    /// <param name="today">The current date.</param>
    /// <param name="tenantIsNew">True for a brand-new tenant (skips the lookup for an existing financial year).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task SeedAsync(Company company, int tenantId, DateOnly today, bool tenantIsNew, CancellationToken cancellationToken)
    {
        if (company.Id <= 0)
        {
            throw new InvalidOperationException(TenancyMessages.SaveCompanyBeforeSeedingItsMasters);
        }

        // Every company has its own fiscal calendar; a new company starts with the year containing today as its current year.
        var (start, end) = FinancialYearFor(today, company.FiscalYearStartMonth);
        var yearName = start.Year == end.Year ? $"FY {start.Year}" : $"FY {start.Year}-{end.Year % 100:D2}";
        var year = FinancialYear.Create(company.Id, yearName, start, end, isCurrent: true);
        year.AssignTenant(tenantId);
        await _financialYears.AddAsync(year, cancellationToken);

        var shift = Shift.Create(company.Id, "General", "GEN", new TimeOnly(9, 0), new TimeOnly(18, 0),
            description: "Default day shift");
        shift.AssignTenant(tenantId);
        await _shifts.AddAsync(shift, cancellationToken);

        foreach (var (code, name, quota, allowNegative) in DefaultLeaveTypes)
        {
            var leaveType = LeaveType.Create(company.Id, name, code, quota, allowNegativeBalance: allowNegative, isPaid: code != "LOP");
            leaveType.AssignTenant(tenantId);
            await _leaveTypes.AddAsync(leaveType, cancellationToken);
        }

        foreach (var (month, day, name) in NationalHolidays)
        {
            var holiday = Holiday.Create(company.Id, name, new DateOnly(today.Year, month, day), HolidayType.Public);
            holiday.AssignTenant(tenantId);
            await _holidays.AddAsync(holiday, cancellationToken);
        }

        foreach (var d in PayheadDefaults.All)
        {
            var payhead = Payhead.Create(company.Id, d.Code, d.Name, d.Type, d.Category, d.CalculationType, d.DefaultValue, d.IsTaxable, d.Formula, d.IsPfWage, d.IsEsiWage);
            payhead.AssignTenant(tenantId);
            await _payheads.AddAsync(payhead, cancellationToken);
        }
    }

    /// <summary>
    /// Returns the financial year that contains <paramref name="today"/> for a year starting in <paramref name="startMonth"/>.
    /// </summary>
    public static (DateOnly Start, DateOnly End) FinancialYearFor(DateOnly today, int startMonth)
    {
        startMonth = startMonth is >= 1 and <= 12 ? startMonth : 4;
        var startYear = today.Month >= startMonth ? today.Year : today.Year - 1;
        var start = new DateOnly(startYear, startMonth, 1);
        return (start, start.AddYears(1).AddDays(-1));
    }
}
