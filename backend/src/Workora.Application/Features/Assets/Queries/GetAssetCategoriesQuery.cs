using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Queries;

/// <summary>Categories in use in the company.</summary>
public record GetAssetCategoriesQuery(Guid? CompanyId) : IRequest<ApiResponse<IReadOnlyList<string>>>;
