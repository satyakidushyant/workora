using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A visit to a client: the employee checks in where they are and checks out when done. One visit is open at a time per employee.
/// </summary>
public class FieldVisit : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Gets the company the visit belongs to (the employee's).</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the employee on the visit.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Gets the employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Gets the client company or person visited.</summary>
    public string ClientName { get; private set; } = string.Empty;

    /// <summary>Gets the purpose of the visit.</summary>
    public string VisitPurpose { get; private set; } = string.Empty;

    /// <summary>Gets when the employee checked in.</summary>
    public DateTimeOffset CheckInTime { get; private set; }

    /// <summary>Gets the latitude at check-in.</summary>
    public decimal CheckInLatitude { get; private set; }

    /// <summary>Gets the longitude at check-in.</summary>
    public decimal CheckInLongitude { get; private set; }

    /// <summary>Gets the address the employee gave at check-in (empty when none).</summary>
    public string CheckInAddress { get; private set; } = string.Empty;

    /// <summary>Gets when the employee checked out; null while the visit is open.</summary>
    public DateTimeOffset? CheckOutTime { get; private set; }

    /// <summary>Gets the latitude at check-out, when the phone gave one.</summary>
    public decimal? CheckOutLatitude { get; private set; }

    /// <summary>Gets the longitude at check-out, when the phone gave one.</summary>
    public decimal? CheckOutLongitude { get; private set; }

    /// <summary>Gets the kilometres travelled to reach this visit, worked out by the server from the day's locations.</summary>
    public decimal DistanceTraveledKm { get; private set; }

    /// <summary>Gets the notes written at check-out.</summary>
    public string? MeetingNotes { get; private set; }

    /// <summary>Gets a link to a signature or photo; not used yet.</summary>
    public string? SignatureUrl { get; private set; }

    /// <summary>Gets whether the employee is still checked in.</summary>
    public bool IsOpen => CheckOutTime == null;

    private readonly List<FieldVisitFile> _files = new();

    /// <summary>Gets the client's signature and the photos (FR-27.2).</summary>
    public IReadOnlyCollection<FieldVisitFile> Files => _files.AsReadOnly();

    /// <summary>Gets the client's signature, if signed.</summary>
    public FieldVisitFile? Signature => _files.FirstOrDefault(f => f.Kind == FieldVisitFileKind.Signature);

    /// <summary>Gets how many photos there are.</summary>
    public int PhotoCount => _files.Count(f => f.Kind == FieldVisitFileKind.Photo);

    private FieldVisit() { } // EF Core

    /// <summary>Checks an employee in at a client.</summary>
    public static FieldVisit CheckIn(int companyId, int employeeId, string clientName, string visitPurpose, decimal latitude, decimal longitude,
        string? address, DateTimeOffset at, decimal distanceKm)
    {
        if (string.IsNullOrWhiteSpace(clientName)) throw new DomainException(FieldTrackingMessages.ClientNameRequired);
        if (string.IsNullOrWhiteSpace(visitPurpose)) throw new DomainException(FieldTrackingMessages.PurposeRequired);
        return new FieldVisit
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            ClientName = clientName.Trim(),
            VisitPurpose = visitPurpose.Trim(),
            CheckInTime = at,
            CheckInLatitude = latitude,
            CheckInLongitude = longitude,
            CheckInAddress = address?.Trim() ?? string.Empty,
            DistanceTraveledKm = distanceKm,
        };
    }

    /// <summary>Checks the employee out, with notes and where they were when the phone gave a location.</summary>
    public void CheckOut(decimal? latitude, decimal? longitude, string? notes, DateTimeOffset at)
    {
        if (!IsOpen) throw new DomainException(FieldTrackingMessages.AlreadyCheckedOut);
        CheckOutTime = at < CheckInTime ? CheckInTime : at;
        CheckOutLatitude = latitude;
        CheckOutLongitude = longitude;
        MeetingNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    /// <summary>
    /// Adds the client's signature (in place of an earlier one, which is returned so the caller knows it went) or a photo, up to
    /// <see cref="FieldLimits.MaxPhotos"/>.
    /// </summary>
    public (FieldVisitFile Added, FieldVisitFile? Replaced) AddFile(FieldVisitFileKind kind, string fileKey, string contentType, long sizeBytes,
        string? signedBy, decimal? latitude, decimal? longitude, DateTimeOffset at)
    {
        if (kind == FieldVisitFileKind.Photo && PhotoCount >= FieldLimits.MaxPhotos) throw new DomainException(FieldTrackingMessages.PhotosFull);
        if (kind == FieldVisitFileKind.Signature && string.IsNullOrWhiteSpace(signedBy)) throw new DomainException(FieldTrackingMessages.SignedByRequired);
        var replaced = kind == FieldVisitFileKind.Signature ? Signature : null;
        if (replaced != null) _files.Remove(replaced);
        var file = FieldVisitFile.Create(this, kind, fileKey, contentType, sizeBytes, signedBy, latitude, longitude, at);
        _files.Add(file);
        return (file, replaced);
    }

    /// <summary>Removes the signature or a photo.</summary>
    public void RemoveFile(FieldVisitFile file) => _files.Remove(file);
}
