using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Tasks;

/// <summary>Works out the signed-in <see cref="TaskActor"/>.</summary>
public interface ITaskActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<TaskActor> ResolveAsync(CancellationToken cancellationToken);
}
