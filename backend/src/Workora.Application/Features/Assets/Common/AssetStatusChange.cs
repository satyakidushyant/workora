using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Assets.Common;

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
