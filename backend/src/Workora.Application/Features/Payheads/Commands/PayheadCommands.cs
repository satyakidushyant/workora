using System.Text.Json.Serialization;
using MediatR;
using Workora.Application.Common.Serialization;
using Workora.Application.Features.Payheads.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payheads.Commands;

/// <summary>The fields of a payhead.</summary>
public interface IPayheadFields
{
    /// <summary>Code, e.g. HRA; stored in capitals.</summary>
    string? Code { get; }

    /// <summary>Name, e.g. House rent allowance.</summary>
    string? Name { get; }

    /// <summary>Earning or deduction.</summary>
    ComponentType Type { get; }

    /// <summary>Fixed, variable, reimbursement or statutory.</summary>
    PayheadCategory Category { get; }

    /// <summary>A fixed amount, a % of basic or a % of gross.</summary>
    CalculationType CalculationType { get; }

    /// <summary>The usual monthly amount, or the percentage.</summary>
    decimal DefaultValue { get; }

    /// <summary>The formula, when worked out by one.</summary>
    string? Formula { get; }

    /// <summary>Whether the earning counts towards PF wages; null is no.</summary>
    bool? IsPfWage { get; }

    /// <summary>Whether the earning counts towards ESI wages; null is the usual (every earning but a reimbursement).</summary>
    bool? IsEsiWage { get; }
}

/// <summary>Adds a payhead to the active company.</summary>
public sealed record CreatePayheadCommand(string? Code, string? Name, ComponentType Type, PayheadCategory Category, CalculationType CalculationType,
    decimal DefaultValue, bool IsTaxable = true, [property: JsonConverter(typeof(PlainTextJsonConverter))] string? Formula = null,
    bool? IsPfWage = null, bool? IsEsiWage = null)
    : IPayheadFields, IRequest<ApiResponse<PayheadDto>>;

/// <summary>Changes a payhead; the code only while no salary structure uses it.</summary>
public sealed record UpdatePayheadCommand(Guid Id, string? Code, string? Name, ComponentType Type, PayheadCategory Category,
    CalculationType CalculationType, decimal DefaultValue, bool IsTaxable = true, [property: JsonConverter(typeof(PlainTextJsonConverter))] string? Formula = null,
    bool? IsPfWage = null, bool? IsEsiWage = null)
    : IPayheadFields, IRequest<ApiResponse<PayheadDto>>;

/// <summary>Offers a payhead for new structures again, or stops offering it.</summary>
public sealed record SetPayheadActiveCommand(Guid Id, bool IsActive) : IRequest<ApiResponse<PayheadDto>>;

/// <summary>Removes a payhead no salary structure uses.</summary>
public sealed record DeletePayheadCommand(Guid Id) : IRequest<ApiResponse<bool>>;

/// <summary>Adds the usual payheads the active company does not have yet.</summary>
public sealed record AddDefaultPayheadsCommand : IRequest<ApiResponse<PayheadListDto>>;

/// <summary>The body of <c>PATCH /payheads/{id}/active</c>.</summary>
public sealed record SetPayheadActiveRequest(bool IsActive);
