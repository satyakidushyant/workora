using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Which monthly file to produce.
/// </summary>
public enum StatutoryReturnKind
{
    /// <summary>EPF electronic challan cum return (ECR) text file.</summary>
    EpfEcr = 1,

    /// <summary>ESIC monthly contribution upload (CSV).</summary>
    EsicMonthly = 2,

    /// <summary>Professional tax register (CSV).</summary>
    ProfessionalTax = 3
}
