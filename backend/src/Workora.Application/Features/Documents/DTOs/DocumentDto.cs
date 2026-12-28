using Workora.Application.Features.Documents.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Documents.DTOs;

/// <summary>A document with what the caller may do with it. <c>DaysToExpiry</c> is negative once expired.</summary>
public record DocumentDto(Guid Id, Guid? EmployeeId, string? EmployeeName, string? EmployeeCode, string Title, DocumentCategory Category,
    DateOnly? IssueDate, DateOnly? ExpiryDate, int? DaysToExpiry, bool IsShared, string FileName, string ContentType, long FileSizeBytes,
    DocumentStatus Status, string? UploadedByName, DateTimeOffset UploadedAt, string? ReviewedByName, DateTimeOffset? ReviewedAt, string? RejectReason,
    bool IsMine, DocumentActionsDto Actions)
{
    /// <summary>Maps a document for the actor.</summary>
    public static DocumentDto From(Document d, DocumentActor actor, DateOnly today)
    {
        var employee = d.Employee;
        return new DocumentDto(d.Uuid, employee?.Uuid, employee == null ? null : $"{employee.FirstName} {employee.LastName}".Trim(), employee?.EmployeeCode,
            d.Title, d.Category, d.IssueDate, d.ExpiryDate, d.DaysToExpiry(today), d.IsShared, d.FileName, d.ContentType, d.FileSizeBytes,
            d.Status, d.UploadedByName, d.UploadedAt, d.ReviewedByName, d.ReviewedAt, d.RejectReason,
            actor.IsOwn(d), actor.Actions(d));
    }
}
