using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for policies, their versions and employees' acknowledgments.
/// </summary>
public interface IPolicyRepository : IRepository<Policy>
{
    /// <summary>A policy with its versions, tracked.</summary>
    Task<Policy?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>A page of a company's policies with their versions.</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="publishedOnly">Only published policies (for employees).</param>
    /// <param name="status">Only this status.</param>
    /// <param name="category">Only this category.</param>
    /// <param name="searchTerm">Title or summary.</param>
    /// <param name="toAcknowledgeBy">Only policies whose current version this employee has yet to acknowledge.</param>
    /// <param name="pageNumber">Page, from 1.</param>
    /// <param name="pageSize">Page size.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<(IReadOnlyList<Policy> Items, int TotalCount)> GetPagedAsync(int companyId, bool publishedOnly, PolicyStatus? status, PolicyCategory? category,
        string? searchTerm, int? toAcknowledgeBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>How many of the company's policies are published, drafts and archived.</summary>
    Task<(int Published, int Drafts, int Archived)> CountAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>How many published policies ask the employee for an acknowledgment they have not given for the current version.</summary>
    Task<int> CountToAcknowledgeAsync(int companyId, int employeeId, CancellationToken cancellationToken = default);

    /// <summary>When the employee acknowledged each of these versions (missing: not acknowledged).</summary>
    Task<IReadOnlyDictionary<int, DateTimeOffset>> GetAcknowledgedAtAsync(int employeeId, IReadOnlyCollection<int> versionIds, CancellationToken cancellationToken = default);

    /// <summary>The employee's latest acknowledgment of any version of the policy, with its version.</summary>
    Task<PolicyAcknowledgment?> GetLatestAcknowledgmentAsync(int policyId, int employeeId, CancellationToken cancellationToken = default);

    /// <summary>How many current employees acknowledged each of these versions.</summary>
    Task<IReadOnlyDictionary<int, int>> CountAcknowledgedAsync(int companyId, IReadOnlyCollection<int> versionIds, CancellationToken cancellationToken = default);

    /// <summary>The company's current employees (not resigned or terminated): who is asked to acknowledge.</summary>
    Task<int> CountAudienceAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Whether the employee acknowledged the version.</summary>
    Task<bool> HasAcknowledgedAsync(int versionId, int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Adds an acknowledgment.</summary>
    Task AddAcknowledgmentAsync(PolicyAcknowledgment acknowledgment, CancellationToken cancellationToken = default);

    /// <summary>The company's current employees with when they acknowledged the version (FR-35.3).</summary>
    Task<(IReadOnlyList<PolicyAcknowledgmentEntry> Items, int TotalCount)> GetAcknowledgmentsAsync(int companyId, int versionId,
        PolicyAcknowledgmentFilter? filter, int? departmentId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>A version with its policy, read-only.</summary>
    Task<PolicyVersion?> GetVersionAsync(int versionId, CancellationToken cancellationToken = default);
}
