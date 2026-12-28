using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Commands;

/// <summary>The signed-in employee uploads a proof for a section of their declaration (FR-29.5).</summary>
public record AddMyTaxProofCommand(int FinancialYearStart, TaxProofSection Section, decimal Amount, string? Description, UploadedFile? File)
    : IRequest<ApiResponse<TaxDeclarationDto>>;

/// <summary>The signed-in employee takes back a proof Finance has not checked yet.</summary>
public record DeleteMyTaxProofCommand(Guid ProofId) : IRequest<ApiResponse<TaxDeclarationDto>>;

/// <summary>Finance verifies a proof or rejects it with a reason.</summary>
public record ReviewTaxProofCommand(Guid DeclarationId, Guid ProofId, bool Accept, string? Comments) : IRequest<ApiResponse<TaxDeclarationDto>>;

/// <summary>Finance closes proof checking of a declaration (tax then follows the verified proofs) or opens it again.</summary>
public record SetTaxProofsClosedCommand(Guid DeclarationId, bool Close) : IRequest<ApiResponse<TaxDeclarationDto>>;
