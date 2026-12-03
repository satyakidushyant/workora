using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Workora.API.Models;

/// <summary>
/// Payload for posting a ticket comment.
/// </summary>
public record AddCommentPayload(int UserId, string CommentText, string? AttachmentUrl, bool IsInternalOnly);
