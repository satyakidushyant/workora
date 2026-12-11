using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Commands;

/// <summary>
/// Command to delete a department.
/// </summary>
public record DeleteDepartmentCommand(Guid Id) : IRequest<ApiResponse<bool>>;
