using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Fills the company uuid of leave type DTOs (FR-AC.17): a leave type has no company navigation, so the uuids are looked up in one query.
/// </summary>
public static class LeaveTypeCompanyUuids
{
    /// <summary>Sets <see cref="LeaveTypeDto.CompanyId"/> of each DTO from the leave type at the same position.</summary>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="types">The leave types that were mapped.</param>
    /// <param name="dtos">Their DTOs, in the same order.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>A task that completes when the DTOs are filled.</returns>
    public static async Task FillAsync(IEntityIdResolver ids, IReadOnlyList<LeaveType> types, IReadOnlyList<LeaveTypeDto> dtos,
        CancellationToken cancellationToken)
    {
        var companies = await ids.FindUuidsAsync<Company>(types.Select(t => t.CompanyId), cancellationToken);
        for (var i = 0; i < types.Count; i++)
        {
            dtos[i].CompanyId = companies.GetValueOrDefault(types[i].CompanyId);
        }
    }
}
