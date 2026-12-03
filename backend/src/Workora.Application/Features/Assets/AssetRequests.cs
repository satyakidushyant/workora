using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets;

/// <summary>Lists the company's assets.</summary>
public record GetAssetsQuery : PagedQueryBase, IRequest<ApiResponse<AssetPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter.</summary>
    public AssetStatus? Status { get; init; }

    /// <summary>Optional category filter.</summary>
    public string? Category { get; init; }

    /// <summary>Only assets this employee has now.</summary>
    public int? EmployeeId { get; init; }
}

/// <summary>An asset with its hand-over history.</summary>
public record GetAssetQuery(int Id) : IRequest<ApiResponse<AssetDetailDto>>;

/// <summary>Categories in use in the company.</summary>
public record GetAssetCategoriesQuery(int? CompanyId) : IRequest<ApiResponse<IReadOnlyList<string>>>;

/// <summary>Assets the signed-in employee has or had.</summary>
public record GetMyAssetsQuery : IRequest<ApiResponse<IReadOnlyList<MyAssetDto>>>;

/// <summary>Details of an asset, as entered.</summary>
public abstract record AssetFields
{
    /// <summary>Display name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Tag printed on the asset.</summary>
    public string AssetTag { get; init; } = string.Empty;

    /// <summary>Category.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Serial number.</summary>
    public string? SerialNumber { get; init; }

    /// <summary>What it cost.</summary>
    public decimal? PurchaseCost { get; init; }

    /// <summary>When it was bought.</summary>
    public DateOnly? PurchaseDate { get; init; }

    /// <summary>Notes.</summary>
    public string? Notes { get; init; }
}

/// <summary>Registers an asset.</summary>
public record CreateAssetCommand : AssetFields, IRequest<ApiResponse<AssetDetailDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }
}

/// <summary>Changes an asset's details.</summary>
public record UpdateAssetCommand : AssetFields, IRequest<ApiResponse<AssetDetailDto>>
{
    /// <summary>The asset (from the route).</summary>
    public int Id { get; init; }
}

/// <summary>Hands an available asset to an employee.</summary>
public record AssignAssetCommand(int Id, int EmployeeId, DateOnly AssignedDate, string? Notes) : IRequest<ApiResponse<AssetDetailDto>>;

/// <summary>Body of the assign endpoint.</summary>
public record AssignAssetRequest(int EmployeeId, DateOnly AssignedDate, string? Notes);

/// <summary>Takes an asset back from its holder.</summary>
public record ReturnAssetCommand(int Id, DateOnly ReturnedDate, string? Condition, bool NeedsRepair) : IRequest<ApiResponse<AssetDetailDto>>;

/// <summary>Body of the return endpoint.</summary>
public record ReturnAssetRequest(DateOnly ReturnedDate, string? Condition, bool NeedsRepair);

/// <summary>What happens to an asset that is not with anyone.</summary>
public enum AssetStatusChange
{
    /// <summary>Send for repair.</summary>
    Repair = 1,

    /// <summary>Back from repair.</summary>
    Repaired = 2,

    /// <summary>Out of use for good.</summary>
    Retire = 3
}

/// <summary>Sends an asset for repair, brings it back, or retires it.</summary>
public record ChangeAssetStatusCommand(int Id, AssetStatusChange Change) : IRequest<ApiResponse<AssetDetailDto>>;

/// <summary>Rules shared by create and update.</summary>
public abstract class AssetFieldsValidator<T> : AbstractValidator<T> where T : AssetFields
{
    /// <summary>Initializes the rules.</summary>
    protected AssetFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(150);
        RuleFor(x => x.AssetTag).NotEmpty().WithMessage("Enter the asset tag.").MaximumLength(50)
            .Matches("^[A-Za-z0-9][A-Za-z0-9._/-]*$").WithMessage("Use letters, digits, dots, dashes or slashes.");
        RuleFor(x => x.Category).NotEmpty().WithMessage("Enter a category.").MaximumLength(100);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.PurchaseCost).InclusiveBetween(0m, 100_000_000m).When(x => x.PurchaseCost.HasValue)
            .WithMessage("Enter a cost between 0 and 10,00,00,000.");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

/// <summary>Validates <see cref="CreateAssetCommand"/>.</summary>
public class CreateAssetCommandValidator : AssetFieldsValidator<CreateAssetCommand> { }

/// <summary>Validates <see cref="UpdateAssetCommand"/>.</summary>
public class UpdateAssetCommandValidator : AssetFieldsValidator<UpdateAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateAssetCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}

/// <summary>Validates <see cref="AssignAssetCommand"/>.</summary>
public class AssignAssetCommandValidator : AbstractValidator<AssignAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AssignAssetCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose an employee.");
        RuleFor(x => x.AssignedDate).NotEmpty().WithMessage("Enter the date.");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

/// <summary>Validates <see cref="ReturnAssetCommand"/>.</summary>
public class ReturnAssetCommandValidator : AbstractValidator<ReturnAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReturnAssetCommandValidator()
    {
        RuleFor(x => x.ReturnedDate).NotEmpty().WithMessage("Enter the date.");
        RuleFor(x => x.Condition).NotEmpty().When(x => x.NeedsRepair).WithMessage("Say what needs repairing.");
        RuleFor(x => x.Condition).MaximumLength(500);
    }
}

/// <summary>Validates <see cref="ChangeAssetStatusCommand"/>.</summary>
public class ChangeAssetStatusCommandValidator : AbstractValidator<ChangeAssetStatusCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ChangeAssetStatusCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Change).IsInEnum();
    }
}
