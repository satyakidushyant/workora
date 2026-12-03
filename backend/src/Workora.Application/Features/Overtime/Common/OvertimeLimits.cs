using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Overtime.Common;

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
