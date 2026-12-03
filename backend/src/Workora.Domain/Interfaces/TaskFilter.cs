using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Filters for a task list.</summary>
public record TaskFilter(TaskItemStatus? Status, bool OpenOnly, TaskPriority? Priority, int? AssigneeEmployeeId, DateOnly? OverdueBefore, string? SearchTerm);
