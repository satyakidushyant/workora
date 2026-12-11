using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Shifts.DTOs;

/// <summary>
/// Data transfer object representing a shift schedule.
/// </summary>
public record ShiftDto(
    Guid Id,
    Guid CompanyId,
    Guid? BranchId,
    string Name,
    string Code,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool SpansMidnight,
    int GracePeriodMinutes,
    int BreakMinutes,
    decimal? HalfDayHours,
    decimal? FullDayHours,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Maps a shift; the company and branch uuids come from the caller (a shift has no navigation to them).</summary>
    /// <param name="s">The shift.</param>
    /// <param name="companyUuid">The company's uuid.</param>
    /// <param name="branchUuid">The branch's uuid, or null.</param>
    /// <returns>The DTO.</returns>
    public static ShiftDto From(Shift s, Guid companyUuid, Guid? branchUuid) => new(s.Uuid, companyUuid, branchUuid, s.Name, s.Code, s.StartTime,
        s.EndTime, s.SpansMidnight, s.GracePeriodMinutes, s.BreakMinutes, s.HalfDayHours, s.FullDayHours, s.Description, s.IsActive, s.CreatedAt);

    /// <summary>Maps shifts, looking their company and branch uuids up in two batched queries.</summary>
    /// <param name="shifts">The shifts.</param>
    /// <param name="ids">The uuid resolver.</param>
    /// <param name="cancellationToken">Cancels the lookups.</param>
    /// <returns>The DTOs, in the same order.</returns>
    public static async Task<IReadOnlyList<ShiftDto>> FromAsync(IReadOnlyCollection<Shift> shifts, IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var companies = await ids.FindUuidsAsync<Company>(shifts.Select(s => s.CompanyId), cancellationToken);
        var branches = await ids.FindUuidsAsync<Branch>(shifts.Where(s => s.BranchId.HasValue).Select(s => s.BranchId!.Value), cancellationToken);
        return shifts.Select(s => From(s, companies.GetValueOrDefault(s.CompanyId),
            s.BranchId.HasValue && branches.TryGetValue(s.BranchId.Value, out var branch) ? branch : null)).ToList();
    }
}
