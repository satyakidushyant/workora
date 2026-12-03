using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Takes an employee out of a cycle.</summary>
public record RemoveAppraisalCommand(int Id) : IRequest<ApiResponse<bool>>;
