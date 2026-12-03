using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Closes a cycle once every review is final.</summary>
public record CloseCycleCommand(int Id) : IRequest<ApiResponse<CycleDetailDto>>;
