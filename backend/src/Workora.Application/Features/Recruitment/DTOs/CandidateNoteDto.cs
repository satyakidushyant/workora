using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>An entry on a candidate's timeline.</summary>
public record CandidateNoteDto(Guid Id, CandidateNoteKind Kind, string AuthorName, string Body, DateTimeOffset CreatedAt);
