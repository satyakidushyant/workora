using Microsoft.EntityFrameworkCore;
using Workora.Domain.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Services;

/// <summary>
/// <see cref="IAuditRecordIds"/> over <see cref="AppDbContext"/>. The tenant filter stays on; only the soft-delete and company filters
/// are lifted. Users are the exception: support staff have no tenant, and the keys come from the organization's own trail.
/// </summary>
public sealed class AuditRecordIds : IAuditRecordIds
{
    private static readonly Dictionary<string, Kind> Kinds = new[]
    {
        Of<Company>(), Of<Branch>(), Of<Department>(), Of<Designation>(), Of<Holiday>(), Of<FinancialYear>(), Of<Shift>(), Of<WeeklyOffPolicy>(),
        Of<Employee>(), Of<EmployeeEmergencyContact>(), Of<EmployeeBankDetail>(), Of<EmployeeEmploymentHistory>(),
        Of<User>(), Of<Role>(), Of<Permission>(), Of<Document>(),
        Of<AttendanceRecord>(), Of<AttendanceCorrection>(), Of<AttendanceDevice>(), Of<AttendancePunch>(), Of<QrPoint>(),
        Of<LeaveType>(), Of<LeaveRequest>(), Of<LeaveApproval>(), Of<LeaveBalance>(), Of<LeaveEncashment>(),
        Of<EmployeeShiftAssignment>(), Of<ShiftRoster>(), Of<ShiftRosterDay>(), Of<EmployeeRoster>(), Of<ShiftSwap>(),
        Of<OvertimeRequest>(), Of<FieldVisit>(), Of<FieldVisitFile>(),
        Of<PayrollRun>(), Of<PayrollApprovalLevel>(), Of<PayrollRunApproval>(), Of<Payslip>(), Of<PayslipItem>(), Of<Payhead>(),
        Of<SalaryStructure>(), Of<SalaryComponent>(), Of<EmployeeSalaryAssignment>(), Of<SalaryRevision>(), Of<SalaryArrear>(),
        Of<LoanRecord>(), Of<LoanEmiSchedule>(), Of<ExpenseClaim>(), Of<TaxDeclaration>(), Of<TaxDeclarationProof>(),
        Of<Asset>(), Of<AssetAssignment>(), Of<AssetRepair>(), Of<EmployeeExit>(), Of<EmployeeExitItem>(),
        Of<HelpdeskTicket>(), Of<HelpdeskTicketComment>(), Of<TaskItem>(), Of<TaskComment>(),
        Of<OnboardingChecklist>(), Of<Onboarding>(), Of<OnboardingItem>(), Of<PerformanceCycle>(), Of<Appraisal>(), Of<Goal>(),
        Of<Policy>(), Of<PolicyVersion>(), Of<PolicyAcknowledgment>(), Of<TrainingProgram>(), Of<TrainingEnrollment>(),
        Of<JobPosting>(), Of<Candidate>(), Of<CandidateNote>(), Of<Interview>(), Of<JobOffer>(),
        Of<Announcement>(), Of<EmailTemplate>(), Of<SavedReport>(), Of<SystemSetting>(), Of<UserCompanyAccess>(), Of<AuditArchive>(),
    }.ToDictionary(k => k.Name, StringComparer.Ordinal);

    private readonly AppDbContext _db;

    /// <summary>Initializes a new instance of the <see cref="AuditRecordIds"/> class.</summary>
    /// <param name="db">The database context.</param>
    public AuditRecordIds(AppDbContext db)
    {
        _db = db;
    }

    private sealed record Kind(
        string Name,
        Func<AppDbContext, IReadOnlyCollection<int>, CancellationToken, Task<Dictionary<int, Guid>>> UuidsAsync,
        Func<AppDbContext, Guid, CancellationToken, Task<int?>> IdAsync);

    /// <inheritdoc />
    public IReadOnlyCollection<string> Records => Kinds.Keys;

    private static Kind Of<TEntity>() where TEntity : BaseEntity => new(
        typeof(TEntity).Name,
        (db, ids, cancellationToken) => Rows<TEntity>(db).Where(e => ids.Contains(e.Id)).Select(e => new { e.Id, e.Uuid })
            .ToDictionaryAsync(e => e.Id, e => e.Uuid, cancellationToken),
        (db, uuid, cancellationToken) => Rows<TEntity>(db).Where(e => e.Uuid == uuid).Select(e => (int?)e.Id).FirstOrDefaultAsync(cancellationToken));

    private static IQueryable<TEntity> Rows<TEntity>(AppDbContext db) where TEntity : BaseEntity => typeof(TEntity) == typeof(User)
        ? db.Set<TEntity>().IgnoreQueryFilters().AsNoTracking()
        : db.Set<TEntity>().IgnoreQueryFilters([QueryFilters.SoftDelete, QueryFilters.Company]).AsNoTracking();

    /// <inheritdoc />
    public string? ReferenceOf(string record, string field)
    {
        var type = _db.Model.GetEntityTypes().FirstOrDefault(t => t.ClrType.Name == record && !t.IsOwned());
        var property = type?.FindProperty(field);
        if (property == null || (Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) != typeof(int)) return null;

        var target = property.GetContainingForeignKeys().Select(k => k.PrincipalEntityType.ClrType.Name).FirstOrDefault();
        // Some keys are kept without a foreign key: they are named after the record (ApproverEmployeeId), or say who did something (ApprovedBy).
        target ??= Kinds.Keys.OrderByDescending(k => k.Length).FirstOrDefault(k => field.EndsWith(k + "Id", StringComparison.Ordinal))
                   ?? (field.EndsWith("By", StringComparison.Ordinal) ? nameof(User) : null);
        return target != null && Kinds.ContainsKey(target) ? target : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<(string Record, int Id), Guid>> FindUuidsAsync(IEnumerable<(string Record, int Id)> keys,
        CancellationToken cancellationToken = default)
    {
        var found = new Dictionary<(string Record, int Id), Guid>();
        foreach (var group in keys.Where(k => k.Id > 0 && Kinds.ContainsKey(k.Record)).Distinct().GroupBy(k => k.Record))
        {
            var uuids = await Kinds[group.Key].UuidsAsync(_db, group.Select(k => k.Id).ToList(), cancellationToken);
            foreach (var (id, uuid) in uuids) found[(group.Key, id)] = uuid;
        }

        return found;
    }

    /// <inheritdoc />
    public async Task<(string Record, int Id)?> FindAsync(string? record, Guid uuid, CancellationToken cancellationToken = default)
    {
        foreach (var kind in Kinds.Values.Where(k => record == null || k.Name == record))
        {
            if (await kind.IdAsync(_db, uuid, cancellationToken) is int id) return (kind.Name, id);
        }

        return null;
    }
}
