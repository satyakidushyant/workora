using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Attaches a file to the draft version, or removes its file when <paramref name="Remove"/> is set.</summary>
public record SetPolicyDraftFileCommand(Guid Id, UploadedFile? File, bool Remove = false) : IRequest<ApiResponse<PolicyDetailDto>>;
