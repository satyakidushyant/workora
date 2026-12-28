using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Commands;

/// <summary>
/// Adds the client's signature (in place of an earlier one) or a photo to the signed-in employee's visit, while it is open or on the
/// day of its check-out (FR-27.2).
/// </summary>
public sealed record AddFieldVisitFileCommand(Guid VisitId, FieldVisitFileKind Kind, UploadedFile? File, string? SignedBy = null,
    decimal? Latitude = null, decimal? Longitude = null) : IRequest<ApiResponse<FieldVisitDto>>;

/// <summary>Removes the signature or a photo from the signed-in employee's visit, while it may still be changed.</summary>
public sealed record DeleteFieldVisitFileCommand(Guid VisitId, Guid FileId) : IRequest<ApiResponse<FieldVisitDto>>;
