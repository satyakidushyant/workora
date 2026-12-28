using AutoMapper;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Leave.Mappings;

/// <summary>
/// AutoMapper profile for Leave entities.
/// </summary>
public class LeaveMappingProfile : Profile
{
    /// <summary>
    /// Initializes mapping rules for Leave.
    /// </summary>
    public LeaveMappingProfile()
    {
        CreateMap<LeaveType, LeaveTypeDto>()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid))
            .ForMember(d => d.CompanyId, opt => opt.Ignore());
        // The employee, approver and approval-to-request uuids are filled by LeaveDtoMapping.
        CreateMap<LeaveApproval, LeaveApprovalDto>()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid))
            .ForMember(d => d.LeaveRequestId, opt => opt.Ignore())
            .ForMember(d => d.ApproverEmployeeId, opt => opt.Ignore());

        CreateMap<LeaveRequest, LeaveRequestDto>()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid))
            .ForMember(d => d.LeaveTypeId, opt => opt.MapFrom(s => s.LeaveType != null ? s.LeaveType.Uuid : Guid.Empty))
            .ForMember(d => d.EmployeeId, opt => opt.Ignore())
            .ForMember(d => d.EmployeeName, opt => opt.MapFrom(s => s.Employee != null ? $"{s.Employee.FirstName} {s.Employee.LastName}".Trim() : null))
            .ForMember(d => d.EmployeeCode, opt => opt.MapFrom(s => s.Employee != null ? s.Employee.EmployeeCode : null))
            .ForMember(d => d.LeaveTypeName, opt => opt.MapFrom(s => s.LeaveType != null ? s.LeaveType.Name : null))
            .ForMember(d => d.CanDecide, opt => opt.Ignore())
            .ForMember(d => d.CanCancel, opt => opt.Ignore())
            .ForMember(d => d.Approvals, opt => opt.MapFrom(s => s.Approvals));
    }
}
