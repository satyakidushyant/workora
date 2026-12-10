using MediatR;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

/// <summary>
/// Lists organizations (tenants), one row each, with their current plan, owner and size (FR-02.4, FR-02.10).
/// </summary>
public class GetOrganizationsQueryHandler : IRequestHandler<GetOrganizationsQuery, ApiResponse<PagedResponse<OrganizationDto>>>
{
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly IGenericRepository<User> _users;
    private readonly IGenericRepository<Branch> _branches;
    private readonly ITenantSubscriptionReader _subscriptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetOrganizationsQueryHandler"/> class.
    /// </summary>
    public GetOrganizationsQueryHandler(
        IGenericRepository<Tenant> tenants,
        IGenericRepository<User> users,
        IGenericRepository<Branch> branches,
        ITenantSubscriptionReader subscriptions)
    {
        _tenants = tenants;
        _users = users;
        _branches = branches;
        _subscriptions = subscriptions;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<OrganizationDto>>> Handle(GetOrganizationsQuery request, CancellationToken cancellationToken)
    {
        IEnumerable<Tenant> tenants = _tenants.GetQueryable().ToList();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            tenants = tenants.Where(t =>
                t.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.PrimaryEmail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (t.LegalName != null && t.LegalName.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (request.IsActive.HasValue)
        {
            tenants = tenants.Where(t => t.IsActive == request.IsActive.Value);
        }

        var matching = tenants.ToList();
        var page = matching
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();
        var ids = page.Select(t => t.Id).ToList();

        // The owner is the organization's first user, created when it was registered.
        var owners = _users.GetQueryable()
            .Where(u => u.TenantId != null && ids.Contains(u.TenantId.Value))
            .Select(u => new { TenantId = u.TenantId!.Value, u.Id, u.Email })
            .ToList()
            .GroupBy(u => u.TenantId)
            .ToDictionary(g => g.Key, g => g.OrderBy(u => u.Id).First().Email.Value);
        var branchCounts = _branches.GetQueryable()
            .Where(b => ids.Contains(b.TenantId))
            .GroupBy(b => b.TenantId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(g => g.Key, g => g.Count);

        var items = new List<OrganizationDto>(page.Count);
        foreach (var tenant in page)
        {
            var subscription = await _subscriptions.ReadAsync(tenant.Id, cancellationToken);
            items.Add(new OrganizationDto
            {
                Id = tenant.Id,
                TenantUuid = tenant.Uuid,
                Name = tenant.Name,
                Code = tenant.Code,
                Email = tenant.PrimaryEmail,
                Phone = tenant.Phone,
                OwnerEmail = owners.GetValueOrDefault(tenant.Id),
                Status = tenant.Status.ToString(),
                SubscriptionPlan = subscription.PlanName ?? string.Empty,
                EmployeeCount = subscription.SeatsUsed,
                BranchCount = branchCounts.GetValueOrDefault(tenant.Id),
                IsActive = tenant.IsActive,
                CreatedAt = tenant.CreatedAt,
            });
        }

        var response = new PagedResponse<OrganizationDto>(items, matching.Count, request.PageNumber, request.PageSize);
        return ApiResponse<PagedResponse<OrganizationDto>>.Success(response, PlatformMessages.OrganizationsRetrieved);
    }
}
