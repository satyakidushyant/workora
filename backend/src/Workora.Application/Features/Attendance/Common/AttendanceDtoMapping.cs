using AutoMapper;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Maps attendance rows with the uuids of the people on them (FR-AC.17). The rows hold only their keys, so the
/// AutoMapper profile leaves those members out and they are filled here.
/// </summary>
public static class AttendanceDtoMapping
{
    /// <summary>Maps an employee's attendance record.</summary>
    /// <param name="mapper">The mapper.</param>
    /// <param name="record">The record.</param>
    /// <param name="employeeUuid">The uuid of the employee the record belongs to.</param>
    /// <returns>The DTO.</returns>
    public static AttendanceRecordDto ToDto(this IMapper mapper, AttendanceRecord record, Guid employeeUuid)
    {
        var dto = mapper.Map<AttendanceRecordDto>(record);
        dto.EmployeeId = employeeUuid;
        return dto;
    }

    /// <summary>Maps one employee's attendance records.</summary>
    /// <param name="mapper">The mapper.</param>
    /// <param name="records">The records, all of the same employee.</param>
    /// <param name="employeeUuid">The uuid of that employee.</param>
    /// <returns>The DTOs, in the same order.</returns>
    public static IReadOnlyList<AttendanceRecordDto> ToDtos(this IMapper mapper, IEnumerable<AttendanceRecord> records, Guid employeeUuid) =>
        records.Select(r => mapper.ToDto(r, employeeUuid)).ToList();

    /// <summary>Maps corrections, loaded with their attendance record, with the uuids of the employee and the approvers.</summary>
    /// <param name="mapper">The mapper.</param>
    /// <param name="corrections">The corrections.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The DTOs, in the same order.</returns>
    public static async Task<IReadOnlyList<AttendanceCorrectionDto>> ToDtosAsync(this IMapper mapper, IReadOnlyList<AttendanceCorrection> corrections,
        IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var people = corrections
            .SelectMany(c => new[] { c.AttendanceRecord?.EmployeeId, c.ApproverEmployeeId, c.ManagerEmployeeId })
            .OfType<int>().Distinct().ToList();
        var uuids = await ids.FindUuidsAsync<Employee>(people, cancellationToken);
        return corrections.Select(c =>
        {
            var dto = mapper.Map<AttendanceCorrectionDto>(c);
            dto.EmployeeId = uuids.Of(c.AttendanceRecord?.EmployeeId) ?? Guid.Empty;
            dto.ApproverEmployeeId = uuids.Of(c.ApproverEmployeeId);
            dto.ManagerEmployeeId = uuids.Of(c.ManagerEmployeeId);
            return dto;
        }).ToList();
    }
}
