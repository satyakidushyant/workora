using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;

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
    /// <summary>
    /// Maps an offer loaded with candidate, posting, department and designation: a sent letter says what it said when it was sent, a
    /// draft what it would say now.
    /// </summary>
    public static OfferLetterDto From(JobOffer o, Company? company, DateTimeOffset now)
    {
        var t = o.Letter ?? OfferLetterTerms.Of(o, company);
        return new(t.CompanyName, t.CandidateName, t.JobTitle, t.DepartmentName, t.DesignationTitle, o.OfferedSalary, t.Currency, o.JoiningDate,
            t.Location, t.EmploymentType, o.Notes, o.StatusAt(now), o.SentAt, o.LinkExpiresAt, o.RespondedAt, o.CanRespondAt(now));
    }
}
