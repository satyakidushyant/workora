using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Queries;

/// <summary>A version's attached file, for download.</summary>
public record GetPolicyFileQuery(Guid VersionId) : IRequest<ApiResponse<PolicyFile>>;
