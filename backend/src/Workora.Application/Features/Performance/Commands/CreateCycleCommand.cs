using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Opens a cycle.</summary>
public record CreateCycleCommand : CycleFields, IRequest<ApiResponse<CycleDetailDto>>;
