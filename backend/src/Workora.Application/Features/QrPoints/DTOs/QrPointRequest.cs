namespace Workora.Application.Features.QrPoints.DTOs;

/// <summary>Body for adding or changing a QR point.</summary>
/// <param name="Name">The point name, 2 to 100 characters, unique in the company.</param>
/// <param name="BranchId">The branch, or null for every branch.</param>
public sealed record QrPointRequest(string Name, Guid? BranchId);
