using FluentValidation;
using Workora.Application.Features.PlatformUsers.Commands;
using Workora.Application.Features.PlatformUsers.Common;
using Workora.Application.Features.PlatformUsers.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.PlatformUsers.Validators;

public class InvitePlatformUserCommandValidator : AbstractValidator<InvitePlatformUserCommand>
{
    public InvitePlatformUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage(PlatformUserMessages.EmailRequired)
            .MaximumLength(PlatformUserLimits.EmailMaxLength).EmailAddress().WithMessage(PlatformUserMessages.EmailInvalid);
        RuleFor(x => x.FirstName).NotEmpty().WithMessage(PlatformUserMessages.FirstNameRequired)
            .MaximumLength(PlatformUserLimits.NameMaxLength).WithMessage(PlatformUserMessages.NameTooLong);
        RuleFor(x => x.LastName).NotEmpty().WithMessage(PlatformUserMessages.LastNameRequired)
            .MaximumLength(PlatformUserLimits.NameMaxLength).WithMessage(PlatformUserMessages.NameTooLong);
        RuleFor(x => x.Role).Must(PlatformRoles.IsOne).WithMessage(PlatformUserMessages.RoleInvalid);
    }
}

public class ChangePlatformUserRoleCommandValidator : AbstractValidator<ChangePlatformUserRoleCommand>
{
    public ChangePlatformUserRoleCommandValidator()
    {
        RuleFor(x => x.Uuid).NotEmpty().WithMessage(PlatformUserMessages.NotFound);
        RuleFor(x => x.Role).Must(PlatformRoles.IsOne).WithMessage(PlatformUserMessages.RoleInvalid);
    }
}

public class SetPlatformUserActiveCommandValidator : AbstractValidator<SetPlatformUserActiveCommand>
{
    public SetPlatformUserActiveCommandValidator() => RuleFor(x => x.Uuid).NotEmpty().WithMessage(PlatformUserMessages.NotFound);
}

public class ResendPlatformInvitationCommandValidator : AbstractValidator<ResendPlatformInvitationCommand>
{
    public ResendPlatformInvitationCommandValidator() => RuleFor(x => x.Uuid).NotEmpty().WithMessage(PlatformUserMessages.NotFound);
}

public class GetPlatformUsersQueryValidator : AbstractValidator<GetPlatformUsersQuery>
{
    public GetPlatformUsersQueryValidator() =>
        RuleFor(x => x.Search).MaximumLength(PlatformUserLimits.SearchMaxLength).WithMessage(PlatformUserMessages.SearchTooLong);
}
