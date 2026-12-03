namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body to draft or change an offer.</summary>
public record OfferRequest(int DesignationId, decimal OfferedSalary, DateOnly JoiningDate, string? Notes);
