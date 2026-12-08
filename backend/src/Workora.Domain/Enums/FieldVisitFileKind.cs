namespace Workora.Domain.Enums;

/// <summary>What a file on a field visit is (<c>field_visit_files.kind</c>).</summary>
public enum FieldVisitFileKind
{
    /// <summary>The client's signature, drawn on the phone (PNG); one per visit.</summary>
    Signature = 1,

    /// <summary>A photo taken at the visit (JPG, PNG or WEBP); up to five per visit.</summary>
    Photo = 2
}
