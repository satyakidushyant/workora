namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body to draft or change an offer.</summary>
public record OfferRequest(Guid DesignationId, decimal OfferedSalary, DateOnly JoiningDate, string? Notes);
