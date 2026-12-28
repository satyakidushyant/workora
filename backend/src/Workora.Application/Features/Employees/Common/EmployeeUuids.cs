using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Employees.Common;

/// <summary>
/// Puts the manager and login uuids on employee DTOs (FR-AC.17), one query per kind for the whole list. A manager or login the
/// caller cannot see is left out.
/// </summary>
public static class EmployeeUuids
{
    /// <summary>Fills one DTO.</summary>
    /// <typeparam name="TDto">The DTO type.</typeparam>
    /// <param name="dto">The mapped DTO.</param>
    /// <param name="employee">The employee it was mapped from.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The same DTO.</returns>
    public static async Task<TDto> WithUuidsAsync<TDto>(this TDto dto, Employee employee, IEntityIdResolver ids, CancellationToken cancellationToken)
        where TDto : EmployeeDto
    {
        await new[] { dto }.WithUuidsAsync([employee], ids, cancellationToken);
        return dto;
    }

    /// <summary>Fills a list of DTOs.</summary>
    /// <typeparam name="TDto">The DTO type.</typeparam>
    /// <param name="dtos">The mapped DTOs.</param>
    /// <param name="employees">The employees they were mapped from, in the same order.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The same DTOs.</returns>
    public static async Task<IReadOnlyList<TDto>> WithUuidsAsync<TDto>(this IReadOnlyList<TDto> dtos, IReadOnlyList<Employee> employees,
        IEntityIdResolver ids, CancellationToken cancellationToken)
        where TDto : EmployeeDto
    {
        var managers = await ids.FindUuidsAsync<Employee>(employees.Where(e => e.ManagerId.HasValue).Select(e => e.ManagerId!.Value), cancellationToken);
        var users = await ids.FindUuidsAsync<User>(employees.Where(e => e.UserId.HasValue).Select(e => e.UserId!.Value), cancellationToken);
        for (var i = 0; i < dtos.Count; i++)
        {
            dtos[i].ManagerId = managers.Of(employees[i].ManagerId);
            dtos[i].UserId = users.Of(employees[i].UserId);
        }

        return dtos;
    }
}
