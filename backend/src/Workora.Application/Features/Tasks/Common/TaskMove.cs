using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Tasks.Common;

/// <summary>A move on a task.</summary>
public enum TaskMove
{
    /// <summary>To do → in progress.</summary>
    Start = 1,

    /// <summary>In progress → to do.</summary>
    Pause = 2,

    /// <summary>Hand in for review.</summary>
    Submit = 3,

    /// <summary>Mark done.</summary>
    Complete = 4,

    /// <summary>Review → in progress (with a reason).</summary>
    SendBack = 5,

    /// <summary>Done → in progress.</summary>
    Reopen = 6,

    /// <summary>Drop it.</summary>
    Cancel = 7
}
