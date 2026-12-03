using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime;

/// <summary>Lists requests: everyone's for HR, the direct reports' for managers.</summary>
public record GetOvertimeListQuery : PagedQueryBase, IRequest<ApiResponse<OvertimePageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter (1 pending, 3 approved, 4 rejected, 5 cancelled).</summary>
    public OvertimeRequestStatus? Status { get; init; }

    /// <summary>First day (inclusive).</summary>
    public DateOnly? FromDate { get; init; }

    /// <summary>Last day (inclusive).</summary>
    public DateOnly? ToDate { get; init; }
}

/// <summary>The signed-in employee's requests.</summary>
public record GetMyOvertimeQuery : IRequest<ApiResponse<IReadOnlyList<OvertimeRequestDto>>>;

/// <summary>The signed-in employee asks for overtime on a day.</summary>
public record CreateOvertimeCommand(DateOnly OvertimeDate, TimeOnly StartTime, TimeOnly EndTime, string Reason)
    : IRequest<ApiResponse<OvertimeRequestDto>>;

/// <summary>The signed-in employee withdraws a pending request.</summary>
public record CancelOvertimeCommand(int Id) : IRequest<ApiResponse<OvertimeRequestDto>>;

/// <summary>A reviewer approves (optionally with a comment) or rejects (with a reason).</summary>
public record ReviewOvertimeCommand(int Id, bool Approve, string? Comments) : IRequest<ApiResponse<OvertimeRequestDto>>;

/// <summary>Body of the approve and reject endpoints.</summary>
public record ReviewOvertimeRequest(string? Comments);

/// <summary>Limits on overtime requests.</summary>
public static class OvertimeLimits
{
    /// <summary>Shortest request, in hours.</summary>
    public const decimal MinHours = 0.5m;

    /// <summary>Longest request, in hours.</summary>
    public const decimal MaxHours = 12m;

    /// <summary>How far back a request can go.</summary>
    public const int MaxDaysBack = 60;

    /// <summary>How far ahead overtime can be planned.</summary>
    public const int MaxDaysAhead = 30;
}

/// <summary>Validates <see cref="CreateOvertimeCommand"/>.</summary>
public class CreateOvertimeCommandValidator : AbstractValidator<CreateOvertimeCommand>
{
    /// <summary>Initializes the rules.</summary>
    public CreateOvertimeCommandValidator()
    {
        RuleFor(x => x.OvertimeDate).NotEmpty().WithMessage("Enter the date.");
        RuleFor(x => x).Must(x => Domain.Entities.OvertimeRequest.HoursBetween(x.StartTime, x.EndTime) is >= OvertimeLimits.MinHours and <= OvertimeLimits.MaxHours)
            .WithName("EndTime").WithMessage("Overtime must be between 30 minutes and 12 hours.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Say what the overtime is for.").MaximumLength(500);
    }
}

/// <summary>Validates <see cref="ReviewOvertimeCommand"/>.</summary>
public class ReviewOvertimeCommandValidator : AbstractValidator<ReviewOvertimeCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReviewOvertimeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Comments).NotEmpty().When(x => !x.Approve).WithMessage("Give a reason.");
        RuleFor(x => x.Comments).MaximumLength(500);
    }
}
