using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>The offer letter the candidate sees through their link.</summary>
public record OfferLetterDto(
    string CompanyName,
    string CandidateName,
    string JobTitle,
    string DepartmentName,
    string? DesignationTitle,
    decimal OfferedSalary,
    string Currency,
    DateOnly JoiningDate,
    string Location,
    EmploymentType EmploymentType,
    string? Notes,
    OfferStatus Status,
    DateTimeOffset? SentAt,
    DateTimeOffset? LinkExpiresAt,
    DateTimeOffset? RespondedAt,
    bool CanRespond)
{
    /// <summary>Maps an offer loaded with candidate, posting, department and designation.</summary>
    public static OfferLetterDto From(JobOffer o, Company? company, DateTimeOffset now)
    {
        var job = o.Candidate.JobPosting;
        return new(company?.Name ?? string.Empty, o.Candidate.FullName, job.Title, job.Department?.Name ?? string.Empty, o.Designation?.Title,
            o.OfferedSalary, company?.Currency ?? "INR", o.JoiningDate, job.Location, job.EmploymentType, o.Notes, o.StatusAt(now),
            o.SentAt, o.LinkExpiresAt, o.RespondedAt, o.CanRespondAt(now));
    }
}
