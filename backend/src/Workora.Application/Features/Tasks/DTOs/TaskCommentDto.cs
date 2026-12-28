using Workora.Domain.Enums;

namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>A comment or activity line.</summary>
public record TaskCommentDto(Guid Id, TaskCommentKind Kind, string AuthorName, string Body, DateTimeOffset CreatedAt, bool IsMine);
