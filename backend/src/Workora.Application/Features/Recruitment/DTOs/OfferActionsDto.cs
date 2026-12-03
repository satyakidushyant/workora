namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>What the caller may do with an offer.</summary>
public record OfferActionsDto(bool Edit, bool Send, bool Resend, bool Withdraw);
