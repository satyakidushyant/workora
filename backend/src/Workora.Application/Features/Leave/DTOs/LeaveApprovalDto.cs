namespace Workora.Application.Features.Leave.DTOs;

/// <summary>
/// Data transfer object for a leave approval record.
/// </summary>
public class LeaveApprovalDto
{
    public Guid Id { get; set; }
    public Guid LeaveRequestId { get; set; }
    public Guid? ApproverEmployeeId { get; set; }
    public string ApproverRole { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public DateTimeOffset ActionDate { get; set; }
}
