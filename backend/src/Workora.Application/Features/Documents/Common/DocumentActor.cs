using Workora.Application.Features.Documents.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Documents.Common;

/// <summary>The signed-in user as far as documents go.</summary>
/// <param name="EmployeeId">Their employee record, if any.</param>
/// <param name="Name">Their name, recorded on uploads and checks.</param>
/// <param name="CanView">Holds documents.view: sees the company documents shown to everyone.</param>
/// <param name="CanManage">Holds documents.manage: sees, uploads, checks and deletes every document of the company.</param>
public record DocumentActor(int? EmployeeId, string Name, bool CanView, bool CanManage)
{
    /// <summary>The document is about them.</summary>
    public bool IsOwn(Document d) => d.EmployeeId.HasValue && d.EmployeeId == EmployeeId;

    /// <summary>
    /// May see (and download) the document: HR always; an employee their own documents; holders of documents.view
    /// the company documents shown to everyone. Managers do not see their reports' documents (identity papers are private).
    /// </summary>
    public bool CanSee(Document d) => CanManage || IsOwn(d) || (d.EmployeeId == null && d.IsShared && CanView);

    /// <summary>May upload a document about <paramref name="employeeId"/> (null: a company document).</summary>
    public bool CanUploadFor(int? employeeId) => CanManage || (employeeId.HasValue && employeeId == EmployeeId);

    /// <summary>An upload by this user needs no check: HR uploading for someone else or for the company.</summary>
    public bool UploadsVerified(int? employeeId) => CanManage && (!employeeId.HasValue || employeeId != EmployeeId);

    /// <summary>Allowed changes to a document.</summary>
    public DocumentActionsDto Actions(Document d)
    {
        // An employee may change or remove their own document until HR has verified it.
        var ownOpen = IsOwn(d) && d.Status != DocumentStatus.Verified;
        // Nobody checks their own document.
        var checker = CanManage && d.EmployeeId.HasValue && !IsOwn(d);
        return new DocumentActionsDto(
            Edit: CanManage || ownOpen,
            ReplaceFile: CanManage || ownOpen,
            Verify: checker && d.Status != DocumentStatus.Verified,
            Reject: checker && d.Status == DocumentStatus.Submitted,
            Delete: CanManage || ownOpen);
    }
}
