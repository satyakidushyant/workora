using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Job postings, their candidates (with interviews, offers and timeline) and the offer links.
/// </summary>
public interface IRecruitmentRepository : IRepository<JobPosting>
{
    /// <summary>A posting with its department, tracked.</summary>
    Task<JobPosting?> GetJobAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's postings: open first, then on hold, drafts and closed; newest first within each.</summary>
    Task<(IReadOnlyList<JobPosting> Items, int TotalCount)> GetJobsPagedAsync(int companyId, JobStatus? status, int? departmentId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Number of candidates per stage for each of the postings.</summary>
    Task<IReadOnlyDictionary<int, IReadOnlyDictionary<CandidateStage, int>>> GetStageCountsAsync(IReadOnlyCollection<int> jobPostingIds, CancellationToken cancellationToken = default);

    /// <summary>Open postings, candidates in the pipeline, interviews still to happen, and offers waiting for an answer.</summary>
    Task<(int OpenJobs, int ActiveCandidates, int UpcomingInterviews, int OffersOut)> CountAsync(int companyId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>A candidate with the posting, interviews (and interviewers), offers (and designations) and timeline, tracked.</summary>
    Task<Candidate?> GetCandidateDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Every candidate of a posting, with their interviews and offers.</summary>
    Task<IReadOnlyList<Candidate>> GetCandidatesForJobAsync(int jobPostingId, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's candidates, newest first.</summary>
    Task<(IReadOnlyList<Candidate> Items, int TotalCount)> GetCandidatesPagedAsync(int companyId, int? jobPostingId, CandidateStage? stage, bool activeOnly, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Whether someone with this email is already a candidate for the posting.</summary>
    Task<bool> EmailUsedForJobAsync(int jobPostingId, string email, int? exceptCandidateId, CancellationToken cancellationToken = default);

    /// <summary>Adds a candidate.</summary>
    Task AddCandidateAsync(Candidate candidate, CancellationToken cancellationToken = default);

    /// <summary>The candidate id of an interview round.</summary>
    Task<int?> GetCandidateIdOfInterviewAsync(int interviewId, CancellationToken cancellationToken = default);

    /// <summary>The candidate id of an offer.</summary>
    Task<int?> GetCandidateIdOfOfferAsync(int offerId, CancellationToken cancellationToken = default);

    /// <summary>Interview rounds given to an employee, with the candidate and posting; upcoming first.</summary>
    Task<IReadOnlyList<Interview>> GetInterviewsForInterviewerAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's offers (not drafts unless asked), newest first, with candidate, posting and designation.</summary>
    Task<(IReadOnlyList<JobOffer> Items, int TotalCount)> GetOffersPagedAsync(int companyId, OfferStatus? status, DateTimeOffset now, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>The offer whose current link has this token hash, with candidate, posting, department and designation, tracked.</summary>
    Task<JobOffer?> GetOfferByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
}
