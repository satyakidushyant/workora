using Workora.Domain.Enums;

namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A policy's title, category, summary and whether employees acknowledge it.</summary>
public record PolicyDetailsRequest(string Title, PolicyCategory Category, string? Summary, bool RequiresAcknowledgment);
