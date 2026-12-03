namespace Workora.Application.Common.Security;

/// <summary>
/// How a sensitive value is masked.
/// </summary>
public enum SensitiveMask
{
    /// <summary>Keep only the last four characters (account numbers).</summary>
    LastFour = 1,

    /// <summary>Replace the whole value with an empty string (file links).</summary>
    Hidden = 2
}

/// <summary>
/// Marks a string property of a response DTO as sensitive (MultiTenancy_Architecture.md §7, MT-P-03).
/// A platform user in support mode without <c>superadmin.tenant.sensitive</c> receives the value masked.
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true)]
public sealed class SensitiveDataAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SensitiveDataAttribute"/> class.
    /// </summary>
    /// <param name="mask">How the value is masked.</param>
    public SensitiveDataAttribute(SensitiveMask mask = SensitiveMask.LastFour)
    {
        Mask = mask;
    }

    /// <summary>Gets how the value is masked.</summary>
    public SensitiveMask Mask { get; }
}
