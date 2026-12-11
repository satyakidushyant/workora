using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Workora.API.Controllers.v1;
using Workora.Application.Features.Branches.DTOs;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.CompanyMoves.DTOs;
using Workora.Application.Features.Departments.DTOs;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.OrgChart.DTOs;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Shifts.DTOs;

namespace Workora.ArchitectureTests;

/// <summary>
/// Only uuids appear in URLs, payloads and query strings for the entities converted so far; their int keys never leave the API
/// (FR-AC.17, FR-04.10). Each later step adds its entities, controllers and DTOs to the lists below.
/// </summary>
public class UuidBoundaryTests
{
    /// <summary>The entities whose ids are uuids at the API boundary.</summary>
    private static readonly string[] UuidEntities =
        { "Company", "Branch", "Department", "Designation", "Holiday", "FinancialYear", "Shift", "WeeklyOffPolicy" };

    /// <summary>The controllers of those modules: no route of theirs takes an int.</summary>
    private static readonly Type[] UuidControllers =
    {
        typeof(CompaniesController), typeof(BranchesController), typeof(DepartmentsController), typeof(DesignationsController),
        typeof(HolidaysController), typeof(FinancialYearsController), typeof(ShiftsController)
    };

    /// <summary>DTOs whose own <c>Id</c> is the id of one of those entities.</summary>
    private static readonly Type[] EntityDtos =
    {
        typeof(CompanyDto), typeof(BranchDto), typeof(DepartmentDto), typeof(DepartmentDetailDto), typeof(DesignationDto), typeof(HolidayDto),
        typeof(FinancialYearDto), typeof(ShiftDto), typeof(WeeklyOffPolicyDto), typeof(WeeklyOffPolicyBranchDto), typeof(OrgChartCompanyDto),
        typeof(OrgChartDepartmentDto), typeof(ConsolidatedCompanyDto), typeof(MoveRefDto), typeof(MoveDesignationDto)
    };

    private static readonly Regex EntityIdName = new($"(?:{string.Join('|', UuidEntities)})Ids?$", RegexOptions.Compiled);

    private static readonly Assembly ApiAssembly = typeof(BranchesController).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(BranchDto).Assembly;

    private static bool IsIntLike(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(int)) return true;
        if (t.IsArray) return IsIntLike(t.GetElementType()!);
        var enumerable = t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? t
            : t.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return t != typeof(string) && enumerable != null && IsIntLike(enumerable.GetGenericArguments()[0]);
    }

    private static IEnumerable<Type> BoundaryTypes() =>
        ApplicationAssembly.GetTypes()
            .Where(t => t.IsPublic && (t.Namespace ?? "").Split('.').Any(p => p is "DTOs" or "Commands" or "Queries")
                || typeof(IBaseRequest).IsAssignableFrom(t))
            .Concat(ApiAssembly.GetTypes().Where(t => t.IsPublic && t.Namespace == "Workora.API.Models"))
            .Where(t => !t.IsAbstract || t.IsInterface)
            .Distinct();

    [Fact]
    public void The_converted_modules_routes_take_no_int()
    {
        static IEnumerable<string> Templates(MemberInfo member) =>
            member.GetCustomAttributes<HttpMethodAttribute>().Select(a => $"{member.Name}: {a.Template}")
                .Concat(member.GetCustomAttributes<RouteAttribute>().Select(r => $"{member.Name}: {r.Template}"));

        var templates = UuidControllers
            .SelectMany(c => Templates(c).Concat(c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(Templates)))
            .Where(t => t.Contains(":int", StringComparison.OrdinalIgnoreCase));

        templates.Should().BeEmpty("routes of {0} take uuids ({{id:guid}})", string.Join(", ", UuidEntities));
    }

    [Fact]
    public void No_action_takes_an_int_id_of_a_converted_entity()
    {
        var controllers = ApiAssembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);
        var offenders = controllers
            .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .SelectMany(m => m.GetParameters().Select(p => (Where: $"{c.Name}.{m.Name}", Parameter: p))))
            .Where(x => IsIntLike(x.Parameter.ParameterType)
                && (EntityIdName.IsMatch(Pascal(x.Parameter.Name!))
                    || (x.Parameter.Name == "id" && UuidControllers.Contains(x.Parameter.Member.DeclaringType))))
            .Select(x => $"{x.Where}({x.Parameter.Name})");

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void No_request_or_response_carries_an_int_id_of_a_converted_entity()
    {
        var offenders = BoundaryTypes()
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => (Type: t, Property: p)))
            .Where(x => IsIntLike(x.Property.PropertyType) && EntityIdName.IsMatch(x.Property.Name))
            .Select(x => $"{x.Type.FullName}.{x.Property.Name}");

        offenders.Should().BeEmpty("ids of {0} leave the API as uuids", string.Join(", ", UuidEntities));
    }

    [Fact]
    public void The_converted_entities_dtos_have_uuid_ids()
    {
        EntityDtos.Where(t => t.GetProperty("Id")?.PropertyType != typeof(Guid)).Select(t => t.Name).Should().BeEmpty();
    }

    [Fact]
    public void The_guard_sees_the_types_it_should()
    {
        // A guard that scans nothing passes for the wrong reason.
        BoundaryTypes().Should().Contain(new[] { typeof(BranchDto), typeof(PayrollRunDto) });
        EntityIdName.IsMatch("TargetCompanyId").Should().BeTrue();
        EntityIdName.IsMatch("BranchIds").Should().BeTrue();
        EntityIdName.IsMatch("ShiftRosterId").Should().BeFalse();
        EntityIdName.IsMatch("EmployeeId").Should().BeFalse();
        IsIntLike(typeof(IReadOnlyList<int?>)).Should().BeTrue();
        IsIntLike(typeof(Guid?)).Should().BeFalse();
    }

    private static string Pascal(string name) => char.ToUpperInvariant(name[0]) + name[1..];
}
