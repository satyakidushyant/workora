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
        CreateMap<SalaryComponent, SalaryComponentDto>();
        CreateMap<SalaryStructure, SalaryStructureDto>()
            .ForMember(d => d.Components, opt => opt.MapFrom(s => s.Components));

        CreateMap<EmployeeSalaryAssignment, EmployeeSalaryAssignmentDto>()
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.SalaryStructureName), opt => opt.MapFrom(s => s.SalaryStructure != null ? s.SalaryStructure.Name : string.Empty))
            .ForCtorParam(nameof(EmployeeSalaryAssignmentDto.Components), opt => opt.MapFrom(s => s.SalaryStructure != null ? s.SalaryStructure.Components : new List<SalaryComponent>()));

        CreateMap<PayslipItem, PayslipItemDto>();
        CreateMap<Payslip, PayslipDto>()
            .ForCtorParam(nameof(PayslipDto.PeriodMonth), opt => opt.MapFrom(s => s.PayrollRun != null ? s.PayrollRun.PeriodMonth : 0))
            .ForCtorParam(nameof(PayslipDto.PeriodYear), opt => opt.MapFrom(s => s.PayrollRun != null ? s.PayrollRun.PeriodYear : 0))
            .ForCtorParam(nameof(PayslipDto.IsOffCycle), opt => opt.MapFrom(s => s.PayrollRun != null && s.PayrollRun.RunType == PayrollRunType.OffCycle))
            .ForMember(d => d.Items, opt => opt.MapFrom(s => s.Items));

        CreateMap<PayrollRun, PayrollRunDto>()
            .ForCtorParam(nameof(PayrollRunDto.TotalEmployees), opt => opt.MapFrom(s => s.Payslips.Count))
            .ForCtorParam(nameof(PayrollRunDto.BranchName), opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null))
            .ForMember(d => d.EmployeesWithoutSalary, opt => opt.Ignore());
        CreateMap<PayrollRun, PayrollRunDetailDto>()
            .ForCtorParam(nameof(PayrollRunDetailDto.BranchName), opt => opt.MapFrom(s => s.Branch != null ? s.Branch.Name : null))
            .ForMember(d => d.Payslips, opt => opt.MapFrom(s => s.Payslips))
            .ForMember(d => d.EmployeesWithoutSalary, opt => opt.Ignore());
    }
}
