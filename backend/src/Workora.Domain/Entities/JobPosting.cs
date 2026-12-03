using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A job opening the company is hiring for.
/// Draft → Published (open) ⇄ OnHold → Closed; a closed posting can be reopened.
/// Candidates are added only while it is open; the pipeline carries on while it is on hold or closed.
/// </summary>
public class JobPosting : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// Foreign key identifier for the department.
    /// </summary>
    public int DepartmentId { get; private set; }

    /// <summary>
    /// Navigation property to the department.
    /// </summary>
    public Department Department { get; private set; } = null!;

    /// <summary>
    /// Title of the job.
    /// </summary>
    public string Title { get; private set; } = null!;

    /// <summary>
    /// What the job is about.
    /// </summary>
    public string Description { get; private set; } = null!;

    /// <summary>
    /// Qualifications and skills required.
    /// </summary>
    public string Requirements { get; private set; } = null!;

    /// <summary>
    /// Full-time, contract, internship, etc.
    /// </summary>
    public EmploymentType EmploymentType { get; private set; } = EmploymentType.FullTime;

    /// <summary>
    /// Office, city or "Remote".
    /// </summary>
    public string Location { get; private set; } = null!;

    /// <summary>
    /// Minimum years of relevant experience.
    /// </summary>
    public int ExperienceYearsMin { get; private set; }

    /// <summary>
    /// Maximum years of relevant experience.
    /// </summary>
    public int ExperienceYearsMax { get; private set; }

    /// <summary>
    /// Lower end of the yearly salary range.
    /// </summary>
    public decimal? SalaryMin { get; private set; }

    /// <summary>
    /// Upper end of the yearly salary range.
    /// </summary>
    public decimal? SalaryMax { get; private set; }

    /// <summary>
    /// How many people the company wants to hire.
    /// </summary>
    public int Openings { get; private set; } = 1;

    /// <summary>
    /// Publishing state.
    /// </summary>
    public JobStatus Status { get; private set; } = JobStatus.Draft;

    /// <summary>
    /// Last day to apply (informational).
    /// </summary>
    public DateOnly? ClosingDate { get; private set; }

    private readonly List<Candidate> _candidates = new();

    /// <summary>
    /// Candidates for this posting.
    /// </summary>
    public IReadOnlyCollection<Candidate> Candidates => _candidates.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private JobPosting() { }

    /// <summary>
    /// Takes new candidates.
    /// </summary>
    public bool IsOpen => Status == JobStatus.Published;

    /// <summary>
    /// Creates a draft posting.
    /// </summary>
    public static JobPosting Create(
        int companyId,
        int departmentId,
        string title,
        string description,
        string requirements,
        EmploymentType employmentType,
        string location,
        int experienceYearsMin,
        int experienceYearsMax,
        decimal? salaryMin,
        decimal? salaryMax,
        int openings,
        DateOnly? closingDate)
    {
        var job = new JobPosting { CompanyId = companyId, Status = JobStatus.Draft, IsActive = true };
        job.Set(departmentId, title, description, requirements, employmentType, location, experienceYearsMin, experienceYearsMax, salaryMin, salaryMax, openings, closingDate);
        return job;
    }

    /// <summary>
    /// Changes the details; not once the posting is closed.
    /// </summary>
    public void Update(
        int departmentId,
        string title,
        string description,
        string requirements,
        EmploymentType employmentType,
        string location,
        int experienceYearsMin,
        int experienceYearsMax,
        decimal? salaryMin,
        decimal? salaryMax,
        int openings,
        DateOnly? closingDate)
    {
        if (Status == JobStatus.Closed) throw new DomainException(RecruitmentMessages.JobIsClosed);
        Set(departmentId, title, description, requirements, employmentType, location, experienceYearsMin, experienceYearsMax, salaryMin, salaryMax, openings, closingDate);
    }

    /// <summary>
    /// Opens a draft or a posting on hold.
    /// </summary>
    public void Publish()
    {
        if (Status != JobStatus.Draft && Status != JobStatus.OnHold)
            throw new DomainException(string.Format(RecruitmentMessages.JobIsNotFormat, "a draft or on hold"));
        Status = JobStatus.Published;
    }

    /// <summary>
    /// Pauses an open posting.
    /// </summary>
    public void Hold()
    {
        if (Status != JobStatus.Published) throw new DomainException(string.Format(RecruitmentMessages.JobIsNotFormat, "open"));
        Status = JobStatus.OnHold;
    }

    /// <summary>
    /// Closes the posting.
    /// </summary>
    public void Close()
    {
        if (Status == JobStatus.Closed) throw new DomainException(RecruitmentMessages.JobIsClosed);
        Status = JobStatus.Closed;
    }

    /// <summary>
    /// Reopens a closed posting.
    /// </summary>
    public void Reopen()
    {
        if (Status != JobStatus.Closed) throw new DomainException(string.Format(RecruitmentMessages.JobIsNotFormat, "closed"));
        Status = JobStatus.Published;
    }

    private void Set(
        int departmentId,
        string title,
        string description,
        string requirements,
        EmploymentType employmentType,
        string location,
        int experienceYearsMin,
        int experienceYearsMax,
        decimal? salaryMin,
        decimal? salaryMax,
        int openings,
        DateOnly? closingDate)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(RecruitmentMessages.JobTitleIsRequired);
        if (string.IsNullOrWhiteSpace(description)) throw new DomainException(RecruitmentMessages.JobDescriptionIsRequired);
        if (string.IsNullOrWhiteSpace(requirements)) throw new DomainException(RecruitmentMessages.RequirementsAreRequired);
        if (string.IsNullOrWhiteSpace(location)) throw new DomainException(RecruitmentMessages.LocationIsRequired);
        if (experienceYearsMin < 0) throw new DomainException(RecruitmentMessages.ExperienceCannotBeNegative);
        if (experienceYearsMax < experienceYearsMin) throw new DomainException(RecruitmentMessages.MaxExperienceCannotBeLessThan);
        if (salaryMin < 0 || salaryMax < 0) throw new DomainException(RecruitmentMessages.SalaryCannotBeNegative);
        if (salaryMin.HasValue && salaryMax.HasValue && salaryMax < salaryMin) throw new DomainException(RecruitmentMessages.MaxSalaryCannotBeLessThan);
        if (openings < 1) throw new DomainException(RecruitmentMessages.OpeningsMustBeAtLeastOne);

        DepartmentId = departmentId;
        Title = title.Trim();
        Description = description.Trim();
        Requirements = requirements.Trim();
        EmploymentType = employmentType;
        Location = location.Trim();
        ExperienceYearsMin = experienceYearsMin;
        ExperienceYearsMax = experienceYearsMax;
        SalaryMin = salaryMin;
        SalaryMax = salaryMax;
        Openings = openings;
        ClosingDate = closingDate;
    }
}
