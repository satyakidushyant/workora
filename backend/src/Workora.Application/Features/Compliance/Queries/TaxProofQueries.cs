using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>A proof's file, for someone who may see the company's declarations.</summary>
public record GetTaxProofFileQuery(Guid DeclarationId, Guid ProofId) : IRequest<ApiResponse<TaxProofFile>>;

/// <summary>One of the signed-in employee's own proof files.</summary>
public record GetMyTaxProofFileQuery(Guid ProofId) : IRequest<ApiResponse<TaxProofFile>>;
