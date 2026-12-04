namespace Workora.Application.Features.Policies.DTOs;

/// <summary>The version the employee read; refused when a newer one was published meanwhile.</summary>
public record AcknowledgePolicyRequest(int VersionNumber);
