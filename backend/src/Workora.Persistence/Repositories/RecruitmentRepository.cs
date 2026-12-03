using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository for job postings, candidates, interviews, offers and offer links.
/// </summary>
public class RecruitmentRepository : GenericRepository<JobPosting>, IRecruitmentRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecruitmentRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public RecruitmentRepository(AppDbContext dbContext) : base(dbContext) { }

    private static readonly CandidateStage[] PipelineStages =
        { CandidateStage.Applied, CandidateStage.Screening, CandidateStage.Interview, CandidateStage.Offered };

    /// <inheritdoc />
    public async Task<JobPosting?> GetJobAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<JobPosting>().Include(j => j.Department).FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<JobPosting> Items, int TotalCount)> GetJobsPagedAsync(int companyId, JobStatus? status, int? departmentId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<JobPosting>().AsNoTracking().Where(j => j.CompanyId == companyId);
        if (status.HasValue) q = q.Where(j => j.Status == status.Value);
        if (departmentId.HasValue) q = q.Where(j => j.DepartmentId == departmentId.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(j => j.Title.ToLower().Contains(term) || j.Location.ToLower().Contains(term) || j.Department.Name.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q.Include(j => j.Department)
            .OrderBy(j => j.Status == JobStatus.Published ? 0 : j.Status == JobStatus.OnHold ? 1 : j.Status == JobStatus.Draft ? 2 : 3)
            .ThenByDescending(j => j.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, IReadOnlyDictionary<CandidateStage, int>>> GetStageCountsAsync(IReadOnlyCollection<int> jobPostingIds, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Set<Candidate>().AsNoTracking()
            .Where(c => jobPostingIds.Contains(c.JobPostingId))
            .GroupBy(c => new { c.JobPostingId, c.Stage })
            .Select(g => new { g.Key.JobPostingId, g.Key.Stage, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(r => r.JobPostingId)
            .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<CandidateStage, int>)g.ToDictionary(r => r.Stage, r => r.Count));
    }

    /// <inheritdoc />
    public async Task<(int OpenJobs, int ActiveCandidates, int UpcomingInterviews, int OffersOut)> CountAsync(int companyId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var candidates = _dbContext.Set<Candidate>().AsNoTracking().Where(c => c.CompanyId == companyId);
        var openJobs = await _dbContext.Set<JobPosting>().AsNoTracking()
            .CountAsync(j => j.CompanyId == companyId && j.Status == JobStatus.Published, cancellationToken);
        var active = await candidates.CountAsync(c => PipelineStages.Contains(c.Stage), cancellationToken);
        var interviews = await _dbContext.Set<Interview>().AsNoTracking()
            .CountAsync(i => i.Candidate.CompanyId == companyId && i.Status == InterviewStatus.Scheduled && i.ScheduledAt >= now, cancellationToken);
        var offers = await _dbContext.Set<JobOffer>().AsNoTracking()
            .CountAsync(o => o.Candidate.CompanyId == companyId && o.Status == OfferStatus.Sent && o.LinkExpiresAt > now, cancellationToken);
        return (openJobs, active, interviews, offers);
    }

    /// <inheritdoc />
    public async Task<Candidate?> GetCandidateDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Candidate>()
            .Include(c => c.JobPosting).ThenInclude(j => j.Department)
            .Include(c => c.Interviews).ThenInclude(i => i.Interviewer)
            .Include(c => c.Offers).ThenInclude(o => o.Designation)
            .Include(c => c.Notes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Candidate>> GetCandidatesForJobAsync(int jobPostingId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Candidate>().AsNoTracking()
            .Include(c => c.JobPosting)
            .Include(c => c.Interviews)
            .Include(c => c.Offers)
            .AsSplitQuery()
            .Where(c => c.JobPostingId == jobPostingId)
            .OrderByDescending(c => c.Id)
            .Take(1000)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Candidate> Items, int TotalCount)> GetCandidatesPagedAsync(int companyId, int? jobPostingId, CandidateStage? stage, bool activeOnly, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Candidate>().AsNoTracking().Where(c => c.CompanyId == companyId);
        if (jobPostingId.HasValue) q = q.Where(c => c.JobPostingId == jobPostingId.Value);
        if (stage.HasValue) q = q.Where(c => c.Stage == stage.Value);
        else if (activeOnly) q = q.Where(c => PipelineStages.Contains(c.Stage));
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(c => (c.FirstName + " " + c.LastName).ToLower().Contains(term)
                || ((string)(object)c.Email).ToLower().Contains(term)
                || c.JobPosting.Title.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q.Include(c => c.JobPosting).Include(c => c.Interviews).Include(c => c.Offers)
            .AsSplitQuery()
            .OrderByDescending(c => c.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<bool> EmailUsedForJobAsync(int jobPostingId, string email, int? exceptCandidateId, CancellationToken cancellationToken = default)
    {
        var value = email.Trim().ToLower();
        return await _dbContext.Set<Candidate>().AsNoTracking()
            .AnyAsync(c => c.JobPostingId == jobPostingId && c.Id != (exceptCandidateId ?? 0)
                && ((string)(object)c.Email).ToLower() == value, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddCandidateAsync(Candidate candidate, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Candidate>().AddAsync(candidate, cancellationToken);

    /// <inheritdoc />
    public async Task<int?> GetCandidateIdOfInterviewAsync(int interviewId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Interview>().AsNoTracking().Where(i => i.Id == interviewId).Select(i => (int?)i.CandidateId).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<int?> GetCandidateIdOfOfferAsync(int offerId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<JobOffer>().AsNoTracking().Where(o => o.Id == offerId).Select(o => (int?)o.CandidateId).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Interview>> GetInterviewsForInterviewerAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Interview>().AsNoTracking()
            .Include(i => i.Candidate).ThenInclude(c => c.JobPosting)
            .Include(i => i.Interviewer)
            .Where(i => i.InterviewerEmployeeId == employeeId && i.Status != InterviewStatus.Cancelled)
            .OrderBy(i => i.Status == InterviewStatus.Scheduled ? 0 : 1)
            .ThenBy(i => i.Status == InterviewStatus.Scheduled ? i.ScheduledAt : DateTimeOffset.MinValue)
            .ThenByDescending(i => i.ScheduledAt)
            .Take(500)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<JobOffer> Items, int TotalCount)> GetOffersPagedAsync(int companyId, OfferStatus? status, DateTimeOffset now, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<JobOffer>().AsNoTracking().Where(o => o.Candidate.CompanyId == companyId);
        q = status switch
        {
            OfferStatus.Sent => q.Where(o => o.Status == OfferStatus.Sent && o.LinkExpiresAt > now),
            OfferStatus.Expired => q.Where(o => o.Status == OfferStatus.Sent && o.LinkExpiresAt <= now),
            { } s => q.Where(o => o.Status == s),
            null => q
        };
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(o => (o.Candidate.FirstName + " " + o.Candidate.LastName).ToLower().Contains(term)
                || o.Candidate.JobPosting.Title.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q.Include(o => o.Candidate).ThenInclude(c => c.JobPosting).Include(o => o.Designation)
            .OrderByDescending(o => o.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<JobOffer?> GetOfferByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<JobOffer>()
            .Include(o => o.Candidate).ThenInclude(c => c.JobPosting).ThenInclude(j => j.Department)
            .Include(o => o.Designation)
            .FirstOrDefaultAsync(o => o.TokenHash == tokenHash, cancellationToken);
}
