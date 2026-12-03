using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Mappings;
using Workora.Domain.Entities;
using Xunit;

namespace Workora.Application.UnitTests.Features.Payroll;

/// <summary>
/// The payroll DTOs are positional records, so values that do not match a source member by name must be mapped
/// with ForCtorParam (ForMember is ignored for constructor parameters and the mapping throws).
/// </summary>
public class PayrollMappingTests
{
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<PayrollMappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    [Fact]
    public void Maps_a_run_with_its_payslip_count()
    {
        var run = PayrollRun.Create(1, 11, 2026);
        run.SetPayslips([Payslip.Create(0, 7, "E1", "Asha", 100m, 10m, 90m, [])]);

        var dto = _mapper.Map<PayrollRunDto>(run);

        dto.TotalEmployees.Should().Be(1);
        dto.TotalNetPay.Should().Be(90m);
        _mapper.Map<PayrollRunDetailDto>(run).Payslips.Should().HaveCount(1);
    }

    [Fact]
    public void Maps_a_salary_assignment_without_its_structure()
    {
        var dto = _mapper.Map<EmployeeSalaryAssignmentDto>(EmployeeSalaryAssignment.Create(7, 3, 30000m, new DateOnly(2026, 1, 1)));

        dto.BaseSalary.Should().Be(30000m);
        dto.SalaryStructureName.Should().BeEmpty();
        dto.Components.Should().BeEmpty();
    }
}
