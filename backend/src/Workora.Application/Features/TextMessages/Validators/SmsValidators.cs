using FluentValidation;
using Workora.Application.Features.TextMessages.Commands;
using Workora.Application.Features.TextMessages.Common;
using Workora.Application.Features.TextMessages.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.TextMessages.Validators;

public class SendTestSmsCommandValidator : AbstractValidator<SendTestSmsCommand>
{
    public SendTestSmsCommandValidator()
    {
        RuleFor(x => x.To).NotEmpty().WithMessage(SmsMessages.NumberRequired);
        RuleFor(x => x.To).Must(n => SmsText.Number(n) != null).WithMessage(SmsMessages.NumberInvalid)
            .When(x => !string.IsNullOrWhiteSpace(x.To));
    }
}

public class RetrySmsCommandValidator : AbstractValidator<RetrySmsCommand>
{
    public RetrySmsCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(SmsMessages.NotFound);
    }
}

public class GetSmsLogQueryValidator : AbstractValidator<GetSmsLogQuery>
{
    public GetSmsLogQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue).WithMessage(SmsMessages.StatusInvalid);
        RuleFor(x => x.SearchTerm).MaximumLength(SmsLimits.SearchMaxLength).WithMessage(SmsMessages.SearchTooLong);
        RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(SmsMessages.PageInvalid);
        RuleFor(x => x.PageSize).InclusiveBetween(1, SmsLimits.MaxPageSize).WithMessage(SmsMessages.PageInvalid);
    }
}
