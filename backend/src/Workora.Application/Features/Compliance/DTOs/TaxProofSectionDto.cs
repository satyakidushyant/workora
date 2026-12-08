using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>One section of a declaration: what was declared, what the proofs show, and what tax is worked out with.</summary>
public record TaxProofSectionDto(TaxProofSection Section, decimal Declared, decimal Verified, decimal Pending, decimal Allowed);
