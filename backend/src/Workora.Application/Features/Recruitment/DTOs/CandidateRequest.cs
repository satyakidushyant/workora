namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body to change a candidate's details.</summary>
public record CandidateRequest(string FirstName, string LastName, string Email, string? Phone, string? Source, string? ResumeUrl);
