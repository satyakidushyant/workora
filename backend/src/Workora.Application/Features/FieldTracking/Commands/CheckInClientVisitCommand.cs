using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Commands;

/// <summary>
/// Command to check in at a client location for a field meeting.
/// </summary>
public record CheckInClientVisitCommand(
    int EmployeeId,
    string ClientName,
    string VisitPurpose,
    decimal Latitude,
    decimal Longitude,
    string Address) : IRequest<ApiResponse<FieldVisitDto>>;
