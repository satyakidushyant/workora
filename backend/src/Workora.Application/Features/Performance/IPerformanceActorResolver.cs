using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Performance;

/// <summary>Works out the signed-in <see cref="PerformanceActor"/>.</summary>
public interface IPerformanceActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<PerformanceActor> ResolveAsync(CancellationToken cancellationToken);
}
