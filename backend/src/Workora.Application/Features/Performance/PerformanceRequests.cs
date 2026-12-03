using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance;

// ---------------------------------------------------------------- cycles

/// <summary>Cycles of the active company.</summary>
public record GetCyclesQuery(int? CompanyId = null) : IRequest<ApiResponse<IReadOnlyList<CycleDto>>>;

/// <summary>A cycle with its reviews.</summary>
public record GetCycleQuery(int Id) : IRequest<ApiResponse<CycleDetailDto>>;

/// <summary>Name and dates of a cycle.</summary>
public abstract record CycleFields
{
    /// <summary>Name, for example "H2 2026".</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>First day reviewed.</summary>
    public DateOnly PeriodStart { get; init; }

    /// <summary>Last day reviewed.</summary>
    public DateOnly PeriodEnd { get; init; }

    /// <summary>When reviews should be done.</summary>
    public DateOnly DueDate { get; init; }
}

/// <summary>Opens a cycle.</summary>
public record CreateCycleCommand : CycleFields, IRequest<ApiResponse<CycleDetailDto>>;

/// <summary>Changes an open cycle.</summary>
public record UpdateCycleCommand : CycleFields, IRequest<ApiResponse<CycleDetailDto>>
{
    /// <summary>Cycle.</summary>
    public int Id { get; init; }
}

/// <summary>Adds employees to a cycle: everyone current, or the ones listed.</summary>
public record AddParticipantsCommand : IRequest<ApiResponse<CycleDetailDto>>
{
    /// <summary>Cycle.</summary>
    public int Id { get; init; }

    /// <summary>Every current employee who joined by the end of the period.</summary>
    public bool Everyone { get; init; }

    /// <summary>Chosen employees (when not everyone).</summary>
    public List<int> EmployeeIds { get; init; } = new();
}

/// <summary>Closes a cycle once every review is final.</summary>
public record CloseCycleCommand(int Id) : IRequest<ApiResponse<CycleDetailDto>>;

// ---------------------------------------------------------------- appraisals

/// <summary>Reviews the caller may see (their reports', or all for HR).</summary>
public record GetAppraisalsQuery : PagedQueryBase, IRequest<ApiResponse<AppraisalPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>One cycle.</summary>
    public int? CycleId { get; init; }

    /// <summary>One status.</summary>
    public AppraisalStatus? Status { get; init; }
}

/// <summary>The caller's own reviews.</summary>
public record GetMyAppraisalsQuery : IRequest<ApiResponse<IReadOnlyList<AppraisalDto>>>;

/// <summary>One review.</summary>
public record GetAppraisalQuery(int Id) : IRequest<ApiResponse<AppraisalDto>>;

/// <summary>Steps on a review.</summary>
public enum AppraisalStep
{
    /// <summary>The employee's self review.</summary>
    SelfReview = 1,

    /// <summary>The manager's review.</summary>
    ManagerReview = 2,

    /// <summary>HR's final rating.</summary>
    Finalize = 3
}

/// <summary>Writes a rating with comments.</summary>
public record RateAppraisalCommand(int Id, AppraisalStep Step, int Rating, string? Comments) : IRequest<ApiResponse<AppraisalDto>>;

/// <summary>Body of the rating endpoints.</summary>
public record RateAppraisalRequest(int Rating, string? Comments);

/// <summary>HR-only moves on a review.</summary>
public enum AppraisalMove
{
    /// <summary>Go on without the self review.</summary>
    SkipSelfReview = 1,

    /// <summary>Give the manager review back for another look.</summary>
    ReturnToManager = 2
}

/// <summary>An HR move on a review.</summary>
public record MoveAppraisalCommand(int Id, AppraisalMove Move) : IRequest<ApiResponse<AppraisalDto>>;

/// <summary>Changes who writes the manager review (none means HR).</summary>
public record ChangeReviewerCommand(int Id, int? ReviewerEmployeeId) : IRequest<ApiResponse<AppraisalDto>>;

/// <summary>Body of the reviewer endpoint.</summary>
public record ChangeReviewerRequest(int? ReviewerEmployeeId);

/// <summary>Takes an employee out of a cycle.</summary>
public record RemoveAppraisalCommand(int Id) : IRequest<ApiResponse<bool>>;

// ---------------------------------------------------------------- goals

/// <summary>The caller's own goals.</summary>
public record GetMyGoalsQuery : IRequest<ApiResponse<IReadOnlyList<GoalDto>>>;

/// <summary>Goals the caller may see (their reports', or all for HR).</summary>
public record GetGoalsQuery : PagedQueryBase, IRequest<ApiResponse<GoalPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>One employee.</summary>
    public int? EmployeeId { get; init; }

    /// <summary>One status.</summary>
    public GoalStatus? Status { get; init; }
}

/// <summary>Title, details and date of a goal.</summary>
public abstract record GoalFields
{
    /// <summary>Title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Details.</summary>
    public string? Description { get; init; }

    /// <summary>By when.</summary>
    public DateOnly TargetDate { get; init; }
}

/// <summary>Sets a goal (for the caller when no employee is given).</summary>
public record CreateGoalCommand : GoalFields, IRequest<ApiResponse<GoalDto>>
{
    /// <summary>Whose goal; empty for the caller.</summary>
    public int? EmployeeId { get; init; }
}

/// <summary>Changes a goal.</summary>
public record UpdateGoalCommand : GoalFields, IRequest<ApiResponse<GoalDto>>
{
    /// <summary>Goal.</summary>
    public int Id { get; init; }
}

/// <summary>Records progress on a goal.</summary>
public record UpdateGoalProgressCommand(int Id, int Progress, string? Note) : IRequest<ApiResponse<GoalDto>>;

/// <summary>Body of the progress endpoint.</summary>
public record UpdateGoalProgressRequest(int Progress, string? Note);

/// <summary>Drops a goal.</summary>
public record CancelGoalCommand(int Id) : IRequest<ApiResponse<GoalDto>>;

// ---------------------------------------------------------------- validators

/// <summary>Shared rules for cycles.</summary>
public abstract class CycleFieldsValidator<T> : AbstractValidator<T> where T : CycleFields
{
    /// <summary>Initializes the rules.</summary>
    protected CycleFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(100);
        RuleFor(x => x.PeriodStart).NotEmpty().WithMessage("Enter the first day of the period.");
        RuleFor(x => x.PeriodEnd).NotEmpty().WithMessage("Enter the last day of the period.")
            .GreaterThanOrEqualTo(x => x.PeriodStart).WithMessage("The period cannot end before it starts.");
        RuleFor(x => x.DueDate).NotEmpty().WithMessage("Enter when reviews are due.")
            .GreaterThanOrEqualTo(x => x.PeriodStart).WithMessage("Reviews cannot be due before the period starts.");
    }
}

/// <summary>Validates <see cref="CreateCycleCommand"/>.</summary>
public class CreateCycleCommandValidator : CycleFieldsValidator<CreateCycleCommand> { }

/// <summary>Validates <see cref="UpdateCycleCommand"/>.</summary>
public class UpdateCycleCommandValidator : CycleFieldsValidator<UpdateCycleCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateCycleCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}

/// <summary>Validates <see cref="AddParticipantsCommand"/>.</summary>
public class AddParticipantsCommandValidator : AbstractValidator<AddParticipantsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddParticipantsCommandValidator()
    {
        RuleFor(x => x.EmployeeIds).NotEmpty().When(x => !x.Everyone).WithMessage("Choose at least one employee.");
        RuleFor(x => x.EmployeeIds.Count).LessThanOrEqualTo(1000);
    }
}

/// <summary>Validates <see cref="RateAppraisalCommand"/>.</summary>
public class RateAppraisalCommandValidator : AbstractValidator<RateAppraisalCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RateAppraisalCommandValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage("Choose a rating from 1 to 5.");
        RuleFor(x => x.Comments).NotEmpty().When(x => x.Step != AppraisalStep.Finalize).WithMessage("Write a few words with the rating.");
        RuleFor(x => x.Comments).MaximumLength(4000);
    }
}

/// <summary>Shared rules for goals.</summary>
public abstract class GoalFieldsValidator<T> : AbstractValidator<T> where T : GoalFields
{
    /// <summary>Initializes the rules.</summary>
    protected GoalFieldsValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Enter a title.").MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.TargetDate).NotEmpty().WithMessage("Enter the target date.");
    }
}

/// <summary>Validates <see cref="CreateGoalCommand"/>.</summary>
public class CreateGoalCommandValidator : GoalFieldsValidator<CreateGoalCommand> { }

/// <summary>Validates <see cref="UpdateGoalCommand"/>.</summary>
public class UpdateGoalCommandValidator : GoalFieldsValidator<UpdateGoalCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateGoalCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}

/// <summary>Validates <see cref="UpdateGoalProgressCommand"/>.</summary>
public class UpdateGoalProgressCommandValidator : AbstractValidator<UpdateGoalProgressCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateGoalProgressCommandValidator()
    {
        RuleFor(x => x.Progress).InclusiveBetween(0, 100).WithMessage("Progress goes from 0 to 100.");
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
