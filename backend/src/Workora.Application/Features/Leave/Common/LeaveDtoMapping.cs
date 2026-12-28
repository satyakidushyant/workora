using AutoMapper;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Maps leave requests with the uuids of the employee and the approvers (FR-AC.17). The rows hold only their keys, so the
/// AutoMapper profile leaves those members out and they are filled here, in one batch.
/// </summary>
public static class LeaveDtoMapping
{
    /// <summary>Maps one leave request.</summary>
    /// <param name="mapper">The mapper.</param>
    /// <param name="request">The leave request.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The DTO.</returns>
    public static async Task<LeaveRequestDto> ToDtoAsync(this IMapper mapper, LeaveRequest request, IEntityIdResolver ids,
        CancellationToken cancellationToken) =>
        (await mapper.ToDtosAsync([request], ids, cancellationToken))[0];

    /// <summary>Maps leave requests.</summary>
    /// <param name="mapper">The mapper.</param>
    /// <param name="requests">The leave requests.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The DTOs, in the same order.</returns>
    public static async Task<IReadOnlyList<LeaveRequestDto>> ToDtosAsync(this IMapper mapper, IReadOnlyList<LeaveRequest> requests,
        IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var people = requests
            .SelectMany(r => r.Approvals.Select(a => a.ApproverEmployeeId).Append(r.EmployeeId))
            .Where(id => id > 0).Distinct().ToList();
        var uuids = await ids.FindUuidsAsync<Employee>(people, cancellationToken);
        return requests.Select(r =>
        {
            var dto = mapper.Map<LeaveRequestDto>(r);
            dto.EmployeeId = uuids.Of(r.EmployeeId) ?? Guid.Empty;
            // An approver without an employee record (an HR admin account) is stored as 0 and has no uuid.
            var approvers = r.Approvals.ToDictionary(a => a.Uuid, a => a.ApproverEmployeeId);
            foreach (var approval in dto.Approvals)
            {
                approval.LeaveRequestId = r.Uuid;
                approval.ApproverEmployeeId = uuids.Of(approvers.GetValueOrDefault(approval.Id));
            }

            return dto;
        }).ToList();
    }
}
