using FluentValidation;
using Workora.Application.Features.Broadcasts.Commands;
using Workora.Application.Features.Broadcasts.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Broadcasts.Validators;

/// <summary>Checks <see cref="SendBroadcastCommand"/>.</summary>
public class SendBroadcastCommandValidator : AbstractValidator<SendBroadcastCommand>
{
    /// <summary>Initializes the rules.</summary>
    public SendBroadcastCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage(BroadcastMessages.TitleRequired)
            .Must(t => t == null || t.Trim().Length <= BroadcastLimits.TitleMaxLength).WithMessage(BroadcastMessages.TitleTooLong);
        RuleFor(x => x.Message).NotEmpty().WithMessage(BroadcastMessages.MessageRequired)
            .Must(m => m == null || m.Trim().Length <= BroadcastLimits.MessageMaxLength).WithMessage(BroadcastMessages.MessageTooLong);
        RuleFor(x => x.Kind).IsInEnum().WithMessage(BroadcastMessages.KindInvalid);
        BroadcastAudienceRules.Apply(this, x => x.AllOrganizations, x => x.OrganizationUuids);
    }
}

/// <summary>Checks <see cref="GetBroadcastAudienceQuery"/>.</summary>
public class GetBroadcastAudienceQueryValidator : AbstractValidator<GetBroadcastAudienceQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetBroadcastAudienceQueryValidator() => BroadcastAudienceRules.Apply(this, x => x.AllOrganizations, x => x.OrganizationUuids);
}

/// <summary>Checks <see cref="GetBroadcastsQuery"/>.</summary>
public class GetBroadcastsQueryValidator : AbstractValidator<GetBroadcastsQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetBroadcastsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).WithMessage(BroadcastMessages.PageInvalid);
        RuleFor(x => x.PageSize).InclusiveBetween(1, BroadcastLimits.MaxPageSize).WithMessage(BroadcastMessages.PageInvalid);
    }
}

/// <summary>All organizations, or 1 to 500 chosen ones.</summary>
internal static class BroadcastAudienceRules
{
    public static void Apply<T>(AbstractValidator<T> v, Func<T, bool> all, Func<T, IReadOnlyList<Guid>?> uuids)
    {
        v.RuleFor(x => uuids(x)).Must((x, list) => all(x) || (list != null && list.Any(u => u != Guid.Empty)))
            .WithName("organizationUuids").WithMessage(BroadcastMessages.ChooseOrganizations);
        v.RuleFor(x => uuids(x)).Must(list => list == null || list.Distinct().Count() <= BroadcastLimits.MaxOrganizations)
            .WithName("organizationUuids").WithMessage(BroadcastMessages.TooManyOrganizations);
    }
}

