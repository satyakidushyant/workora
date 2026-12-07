namespace Workora.Domain.Interfaces;

/// <summary>
/// The corrections a reviewer can act on: pending requests of the manager's direct reports, and for HR every open request.
/// The reviewer's own requests are left out.
/// </summary>
/// <param name="ManagerEmployeeId">The reviewer's employee id, when the reviewer approves for their direct reports.</param>
/// <param name="Hr">Whether the reviewer is HR (decides every open request).</param>
/// <param name="ReviewerEmployeeId">The reviewer's own employee id, to leave out their own requests.</param>
public sealed record CorrectionQueue(int? ManagerEmployeeId, bool Hr, int? ReviewerEmployeeId);
