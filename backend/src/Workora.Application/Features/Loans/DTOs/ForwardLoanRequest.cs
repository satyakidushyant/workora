namespace Workora.Application.Features.Loans.DTOs;

/// <summary>HR's optional note when sending a loan request to finance.</summary>
public record ForwardLoanRequest(string? Note);
