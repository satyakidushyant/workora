using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime;

/// <summary>Works out the signed-in user as an overtime reviewer.</summary>
public interface IOvertimeReviewerResolver
{
    /// <summary>The signed-in user as a reviewer.</summary>
    Task<OvertimeReviewer> ResolveAsync(CancellationToken cancellationToken);
}
