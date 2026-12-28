using AutoMapper;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.Mappings;

/// <summary>
/// AutoMapper profile for Salary Structure and Payroll entities.
/// </summary>
public class PayrollMappingProfile : Profile
{
    /// <summary>
    /// Initializes mapping rules for Payroll.
    /// </summary>
    public PayrollMappingProfile()
    {
        CreateMap<SalaryComponent, SalaryComponentDto>()
            .ForCtorParam(nameof(SalaryComponentDto.Id), opt => opt.MapFrom(s => s.Uuid))
            .ForCtorParam(nameof(SalaryComponentDto.SalaryStructureId), opt => opt.MapFrom(s => s.SalaryStructure != null ? s.SalaryStructure.Uuid : Guid.Empty));
        // Company, branch, employee and approver uuids are set after mapping (PayrollUuids or the handler), as the rows hold only the keys.
        CreateMap<SalaryStructure, SalaryStructureDto>()
            .ForCtorParam(nameof(SalaryStructureDto.Id), opt => opt.MapFrom(s => s.Uuid))
            .ForCtorParam(nameof(SalaryStructureDto.CompanyId), opt => opt.MapFrom(_ => Guid.Empty))
            .ForMember(d => d.Components, opt => opt.MapFrom(s => s.Components));

        CreateMap<EmployeeSalaryAssignment, EmployeeSalaryAssignmentDto>()
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.Id), opt => opt.MapFrom(s => s.Uuid))
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.SalaryStructureId), opt => opt.MapFrom(s => s.SalaryStructure != null ? s.SalaryStructure.Uuid : Guid.Empty))
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.EmployeeId), opt => opt.MapFrom(_ => Guid.Empty))
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.SalaryStructureName), opt => opt.MapFrom(s => s.SalaryStructure != null ? s.SalaryStructure.Name : string.Empty))
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.Components), opt => opt.MapFrom(s => s.SalaryStructure != null ? s.SalaryStructure.Components : new List<SalaryComponent>()));

        CreateMap<PayslipItem, PayslipItemDto>()
            .ForCtorParam(nameof(PayslipItemDto.Id), opt => opt.MapFrom(s => s.Uuid));
        CreateMap<Payslip, PayslipDto>()
            .ForCtorParam(nameof(PayslipDto.Id), opt => opt.MapFrom(s => s.Uuid))
            .ForCtorParam(nameof(PayslipDto.PayrollRunId), opt => opt.MapFrom(s => s.PayrollRun != null ? s.PayrollRun.Uuid : Guid.Empty))
            .ForCtorParam(nameof(PayslipDto.EmployeeId), opt => opt.MapFrom(_ => Guid.Empty))
            .ForCtorParam(nameof(PayslipDto.PeriodMonth), opt => opt.MapFrom(s => s.PayrollRun != null ? s.PayrollRun.PeriodMonth : 0))
            .ForCtorParam(nameof(PayslipDto.PeriodYear), opt => opt.MapFrom(s => s.PayrollRun != null ? s.PayrollRun.PeriodYear : 0))
            .ForCtorParam(nameof(PayslipDto.IsOffCycle), opt => opt.MapFrom(s => s.PayrollRun != null && s.PayrollRun.RunType == PayrollRunType.OffCycle))
            .ForMember(d => d.Items, opt => opt.MapFrom(s => s.Items));

        CreateMap<PayrollRun, PayrollRunDto>()
            .ForCtorParam(nameof(PayrollRunDto.Id), opt => opt.MapFrom(s => s.Uuid))
            .ForCtorParam(nameof(PayrollRunDto.CompanyId), opt => opt.MapFrom(_ => Guid.Empty))
            .ForCtorParam(nameof(PayrollRunDto.ApprovedBy), opt => opt.MapFrom(_ => (Guid?)null))
            .ForCtorParam(nameof(PayrollRunDto.BranchId), opt => opt.MapFrom(_ => (Guid?)null))
            .ForCtorParam(nameof(PayrollRunDto.TotalEmployees), opt => opt.MapFrom(s => s.Payslips.Count))
            .ForCtorParam(nameof(PayrollRunDto.BranchName), opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null))
            .ForMember(d => d.EmployeesWithoutSalary, opt => opt.Ignore());
        CreateMap<PayrollRun, PayrollRunDetailDto>()
            .ForCtorParam(nameof(PayrollRunDetailDto.Id), opt => opt.MapFrom(s => s.Uuid))
            .ForCtorParam(nameof(PayrollRunDetailDto.CompanyId), opt => opt.MapFrom(_ => Guid.Empty))
            .ForCtorParam(nameof(PayrollRunDetailDto.ApprovedBy), opt => opt.MapFrom(_ => (Guid?)null))
            .ForCtorParam(nameof(PayrollRunDetailDto.BranchId), opt => opt.MapFrom(_ => (Guid?)null))
            .ForCtorParam(nameof(PayrollRunDetailDto.BranchName), opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null))
            .ForMember(d => d.Payslips, opt => opt.MapFrom(s => s.Payslips))
            .ForMember(d => d.TaxedWithoutPan, opt => opt.Ignore())
            .ForMember(d => d.EmployeesWithoutSalary, opt => opt.Ignore());
    }
}
