using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents an employee's enrollment in a training program.
/// </summary>
public class TrainingEnrollment : TenantEntity
{
    /// <summary>
    /// Foreign key identifier for the training program.
    /// </summary>
    public int TrainingProgramId { get; private set; }

    /// <summary>
    /// Navigation property to the training program.
    /// </summary>
    public TrainingProgram TrainingProgram { get; private set; } = null!;

    /// <summary>
    /// Foreign key identifier for the employee.
    /// </summary>
    public int EmployeeId { get; private set; }

    /// <summary>
    /// Navigation property to the employee.
    /// </summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>
    /// Current enrollment / progress status.
    /// </summary>
    public TrainingStatus Status { get; private set; } = TrainingStatus.Enrolled;

    /// <summary>
    /// Timestamp when program was completed.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private TrainingEnrollment() { }

    /// <summary>
    /// Creates a new TrainingEnrollment instance.
    /// </summary>
    public static TrainingEnrollment Create(int trainingProgramId, int employeeId)
    {
        return new TrainingEnrollment
        {
            TrainingProgramId = trainingProgramId,
            EmployeeId = employeeId,
            Status = TrainingStatus.Enrolled,
            IsActive = true
        };
    }

    /// <summary>
    /// Marks the training program as completed.
    /// </summary>
    public void Complete()
    {
        Status = TrainingStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }
}
