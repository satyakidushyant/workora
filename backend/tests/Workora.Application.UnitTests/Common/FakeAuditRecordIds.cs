using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Common;

/// <summary>An <see cref="IAuditRecordIds"/> for tests, with the uuids of <see cref="FakeEntityIdResolver"/>.</summary>
public sealed class FakeAuditRecordIds : IAuditRecordIds
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Records { get; } = ["Company", "Department", "Employee", "User", "Role"];

    /// <inheritdoc />
    public string? ReferenceOf(string record, string field) => field switch
    {
        "ManagerId" or "EmployeeId" => "Employee",
        "DepartmentId" => "Department",
        _ => null,
    };

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<(string Record, int Id), Guid>> FindUuidsAsync(IEnumerable<(string Record, int Id)> keys,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<(string Record, int Id), Guid>>(
            keys.Distinct().Where(k => Records.Contains(k.Record)).ToDictionary(k => k, k => FakeEntityIdResolver.Uuid(k.Id)));

    /// <inheritdoc />
    public Task<(string Record, int Id)?> FindAsync(string? record, Guid uuid, CancellationToken cancellationToken = default) =>
        Task.FromResult<(string Record, int Id)?>(FakeEntityIdResolver.Id(uuid) is int id && record != null && Records.Contains(record) ? (record, id) : null);
}
