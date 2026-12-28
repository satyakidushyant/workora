using AutoMapper;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.ValueObjects;

namespace Workora.Application.Features.Employees.Mappings;

/// <summary>
/// AutoMapper profile for <see cref="Employee"/> entity and its DTOs.
/// </summary>
public class EmployeeMappingProfile : Profile
{
    /// <summary>
    /// Initializes mapping rules for <see cref="Employee"/>.
    /// </summary>
    public EmployeeMappingProfile()
    {
        CreateMap<EmailAddress, string>().ConvertUsing(e => e != null ? e.Value : string.Empty);

        CreateMap<EmployeeEmergencyContact, EmergencyContactDto>().ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid));
        CreateMap<EmployeeBankDetail, BankDetailDto>().ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid));
        // The department, designation and branch uuids are filled afterwards by EmploymentHistoryUuids (the row has no navigations).
        CreateMap<EmployeeEmploymentHistory, EmploymentHistoryDto>()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid))
            .ForMember(d => d.PreviousDepartmentId, opt => opt.Ignore())
            .ForMember(d => d.NewDepartmentId, opt => opt.Ignore())
            .ForMember(d => d.PreviousDesignationId, opt => opt.Ignore())
            .ForMember(d => d.NewDesignationId, opt => opt.Ignore())
            .ForMember(d => d.PreviousBranchId, opt => opt.Ignore())
            .ForMember(d => d.NewBranchId, opt => opt.Ignore());

        // The manager and login uuids are filled afterwards by EmployeeUuids (the navigations are not always loaded).
        CreateMap<Employee, EmployeeDto>()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid))
            .ForMember(d => d.ManagerId, opt => opt.Ignore())
            .ForMember(d => d.UserId, opt => opt.Ignore())
            .ForMember(d => d.DepartmentId, opt => opt.MapFrom(s => s.Department.Uuid))
            .ForMember(d => d.DesignationId, opt => opt.MapFrom(s => s.Designation.Uuid))
            .ForMember(d => d.BranchId, opt => opt.MapFrom(s => s.Branch.Uuid))
            .ForMember(d => d.FullName, opt => opt.MapFrom(s => $"{s.FirstName} {s.LastName}".Trim()))
            .ForMember(d => d.Email, opt => opt.MapFrom(s => s.Email != null ? s.Email.Value : string.Empty))
            .ForMember(d => d.DepartmentName, opt => opt.MapFrom(s => s.Department != null ? s.Department.Name : null))
            .ForMember(d => d.DesignationTitle, opt => opt.MapFrom(s => s.Designation != null ? s.Designation.Title : null))
            .ForMember(d => d.BranchName, opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null))
            .ForMember(d => d.ManagerName, opt => opt.MapFrom(s => s.Manager != null ? $"{s.Manager.FirstName} {s.Manager.LastName}".Trim() : null));

        CreateMap<Employee, EmployeeDetailDto>()
            .ForMember(d => d.Id, opt => opt.MapFrom(s => s.Uuid))
            .ForMember(d => d.ManagerId, opt => opt.Ignore())
            .ForMember(d => d.UserId, opt => opt.Ignore())
            .ForMember(d => d.DepartmentId, opt => opt.MapFrom(s => s.Department.Uuid))
            .ForMember(d => d.DesignationId, opt => opt.MapFrom(s => s.Designation.Uuid))
            .ForMember(d => d.BranchId, opt => opt.MapFrom(s => s.Branch.Uuid))
            .ForMember(d => d.FullName, opt => opt.MapFrom(s => $"{s.FirstName} {s.LastName}".Trim()))
            .ForMember(d => d.Email, opt => opt.MapFrom(s => s.Email != null ? s.Email.Value : string.Empty))
            .ForMember(d => d.DepartmentName, opt => opt.MapFrom(s => s.Department != null ? s.Department.Name : null))
            .ForMember(d => d.DesignationTitle, opt => opt.MapFrom(s => s.Designation != null ? s.Designation.Title : null))
            .ForMember(d => d.BranchName, opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null))
            .ForMember(d => d.ManagerName, opt => opt.MapFrom(s => s.Manager != null ? $"{s.Manager.FirstName} {s.Manager.LastName}".Trim() : null))
            .ForMember(d => d.EmergencyContacts, opt => opt.MapFrom(s => s.EmergencyContacts))
            .ForMember(d => d.BankDetails, opt => opt.MapFrom(s => s.BankDetails))
            .ForMember(d => d.EmploymentHistory, opt => opt.MapFrom(s => EmploymentHistoryUuids.NewestFirst(s.EmploymentHistory)));
    }
}
