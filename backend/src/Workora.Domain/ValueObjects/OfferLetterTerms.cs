using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.ValueObjects;

/// <summary>
/// What an offer letter says besides the offer's own salary, joining date and notes, kept as it was when the letter was sent: editing
/// the job, the department, the candidate or the company later must not change a letter somebody has already received (FR-14.1).
/// </summary>
/// <param name="CompanyName">The company making the offer.</param>
/// <param name="CandidateName">The candidate.</param>
/// <param name="JobTitle">The job posting's title.</param>
/// <param name="DepartmentName">The department.</param>
/// <param name="DesignationTitle">The designation offered.</param>
/// <param name="Location">Where the job is.</param>
/// <param name="EmploymentType">The kind of employment.</param>
/// <param name="Currency">The currency of the salary.</param>
public sealed record OfferLetterTerms(string CompanyName, string CandidateName, string JobTitle, string DepartmentName, string? DesignationTitle,
    string Location, EmploymentType EmploymentType, string Currency)
{
    /// <summary>The terms as they stand now, for an offer loaded with candidate, posting, department and designation.</summary>
    public static OfferLetterTerms Of(JobOffer offer, Company? company)
    {
        var job = offer.Candidate.JobPosting;
        return new(company?.Name ?? string.Empty, offer.Candidate.FullName, job.Title, job.Department?.Name ?? string.Empty, offer.Designation?.Title,
            job.Location, job.EmploymentType, company?.Currency ?? "INR");
    }
}
