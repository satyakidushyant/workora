using FluentValidation;
using Workora.Domain.Entities;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.AuditLogs.Validators;

/// <summary>Rules of the audit filters.</summary>
public abstract class AuditFilterValidator<T> : AbstractValidator<T> where T : IAuditFilter
{
    /// <summary>Initializes the rules.</summary>
    protected AuditFilterValidator()
    {
        RuleFor(x => x.To).Must((q, to) => !q.From.HasValue || !to.HasValue || to >= q.From).WithMessage(AuditLogMessages.RangeInvalid);
        RuleFor(x => x.SearchTerm).MaximumLength(AuditLimits.MaxSearchLength).WithMessage(AuditLogMessages.SearchTooLong);
        RuleFor(x => x.EntityName).MaximumLength(100);
        RuleFor(x => x.EntityId).MaximumLength(100);
        RuleFor(x => x.Action).MaximumLength(100);
    }
}

/// <summary>Checks <see cref="GetAuditLogsQuery"/>.</summary>
public class GetAuditLogsQueryValidator : AuditFilterValidator<GetAuditLogsQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetAuditLogsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(AuditLogMessages.PageInvalid);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AuditLimits.MaxPageSize).WithMessage(AuditLogMessages.PageInvalid);
    }
}

/// <summary>Checks <see cref="ExportAuditLogsQuery"/>.</summary>
public class ExportAuditLogsQueryValidator : AuditFilterValidator<ExportAuditLogsQuery>;

/// <summary>Checks <see cref="GetAuditLogQuery"/>.</summary>
public class GetAuditLogQueryValidator : AbstractValidator<GetAuditLogQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetAuditLogQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(AuditLogMessages.ValidIdRequired);
    }
}

/// <summary>Checks <see cref="GetRecordHistoryQuery"/>.</summary>
public class GetRecordHistoryQueryValidator : AbstractValidator<GetRecordHistoryQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetRecordHistoryQueryValidator()
    {
        RuleFor(x => x.EntityName).NotEmpty().WithMessage(AuditLogMessages.EntityRequired).MaximumLength(100);
        RuleFor(x => x.EntityId).NotEmpty().WithMessage(AuditLogMessages.EntityRequired).MaximumLength(100);
    }
}

/// <summary>Checks <see cref="GetSignInsQuery"/>.</summary>
public class GetSignInsQueryValidator : AbstractValidator<GetSignInsQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetSignInsQueryValidator()
    {
        RuleFor(x => x.To).Must((q, to) => !q.From.HasValue || !to.HasValue || to >= q.From).WithMessage(AuditLogMessages.RangeInvalid);
        RuleFor(x => x.SearchTerm).MaximumLength(AuditLimits.MaxSearchLength).WithMessage(AuditLogMessages.SearchTooLong);
        RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(AuditLogMessages.PageInvalid);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AuditLimits.MaxPageSize).WithMessage(AuditLogMessages.PageInvalid);
    }
}

/// <summary>Checks <see cref="UpdateAuditRetentionCommand"/>: whole months within the allowed range.</summary>
public class UpdateAuditRetentionCommandValidator : AbstractValidator<UpdateAuditRetentionCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateAuditRetentionCommandValidator() =>
        RuleFor(x => x.KeepMonths).InclusiveBetween(Tenant.AuditKeepMonthsMin, Tenant.AuditKeepMonthsMax)
            .WithMessage(string.Format(AuditLogMessages.KeepMonthsRangeFormat, Tenant.AuditKeepMonthsMin, Tenant.AuditKeepMonthsMax));
}
