using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A training program of a company: a course, workshop or session that employees attend.
/// Draft → Open → Completed; Draft or Open → Cancelled. People are nominated (or sign up) while it is Draft or Open.
/// </summary>
public class TrainingProgram : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The company that runs it.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Title of the program.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>What it covers, if given.</summary>
    public string? Description { get; private set; }

    /// <summary>Subject area.</summary>
    public TrainingCategory Category { get; private set; } = TrainingCategory.Other;

    /// <summary>How it is held.</summary>
    public TrainingMode Mode { get; private set; } = TrainingMode.Classroom;

    /// <summary>Trainer or institute.</summary>
    public string TrainerName { get; private set; } = null!;

    /// <summary>Room, address or meeting link, if given.</summary>
    public string? Location { get; private set; }

    /// <summary>First day.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Last day.</summary>
    public DateOnly EndDate { get; private set; }

    /// <summary>Seats, or null for no limit.</summary>
    public int? Capacity { get; private set; }

    /// <summary>Employees may sign up themselves while it is open and has not started.</summary>
    public bool AllowSelfEnrol { get; private set; }

    /// <summary>Where it stands.</summary>
    public TrainingProgramStatus Status { get; private set; } = TrainingProgramStatus.Draft;

    /// <summary>When it was marked as held.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Why it was cancelled.</summary>
    public string? CancelReason { get; private set; }

    private readonly List<TrainingEnrollment> _enrollments = new();

    /// <summary>Everyone nominated or signed up, withdrawn included.</summary>
    public IReadOnlyCollection<TrainingEnrollment> Enrollments => _enrollments.AsReadOnly();

    /// <summary>Parameterless constructor for EF Core.</summary>
    private TrainingProgram() { }

    /// <summary>Creates a draft program.</summary>
    public static TrainingProgram Create(int companyId, string title, string? description, TrainingCategory category, TrainingMode mode,
        string trainerName, string? location, DateOnly startDate, DateOnly endDate, int? capacity, bool allowSelfEnrol)
    {
        var program = new TrainingProgram { CompanyId = companyId, IsActive = true };
        program.Set(title, description, category, mode, trainerName, location, startDate, endDate, capacity, allowSelfEnrol);
        return program;
    }

    /// <summary>Changes the details while it is a draft or open.</summary>
    public void Update(string title, string? description, TrainingCategory category, TrainingMode mode,
        string trainerName, string? location, DateOnly startDate, DateOnly endDate, int? capacity, bool allowSelfEnrol)
    {
        EnsureOpen();
        if (capacity.HasValue && capacity.Value < SeatsTaken)
            throw new DomainException(string.Format(TrainingMessages.CapacityBelowEnrolledFormat, SeatsTaken));
        Set(title, description, category, mode, trainerName, location, startDate, endDate, capacity, allowSelfEnrol);
    }

    private void Set(string title, string? description, TrainingCategory category, TrainingMode mode,
        string trainerName, string? location, DateOnly startDate, DateOnly endDate, int? capacity, bool allowSelfEnrol)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(TrainingMessages.TitleIsRequired);
        if (string.IsNullOrWhiteSpace(trainerName)) throw new DomainException(TrainingMessages.TrainerIsRequired);
        if (endDate < startDate) throw new DomainException(TrainingMessages.EndBeforeStart);
        if (endDate.DayNumber - startDate.DayNumber >= TrainingLimits.MaxDurationDays) throw new DomainException(TrainingMessages.TooLong);
        if (capacity is < TrainingLimits.CapacityMin or > TrainingLimits.CapacityMax)
            throw new DomainException(string.Format(TrainingMessages.CapacityRangeFormat, TrainingLimits.CapacityMin, TrainingLimits.CapacityMax));
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Category = category;
        Mode = mode;
        TrainerName = trainerName.Trim();
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        StartDate = startDate;
        EndDate = endDate;
        Capacity = capacity;
        AllowSelfEnrol = allowSelfEnrol;
    }

    /// <summary>Not yet completed or cancelled.</summary>
    public bool IsOpen => Status is TrainingProgramStatus.Draft or TrainingProgramStatus.Open;

    /// <summary>Seats in use: everyone not withdrawn.</summary>
    public int SeatsTaken => _enrollments.Count(e => e.Status != TrainingEnrollmentStatus.Withdrawn);

    /// <summary>Seats left, or null for no limit.</summary>
    public int? SeatsLeft => Capacity.HasValue ? Math.Max(0, Capacity.Value - SeatsTaken) : null;

    /// <summary>People who completed it.</summary>
    public int CompletedCount => _enrollments.Count(e => e.Status == TrainingEnrollmentStatus.Completed);

    /// <summary>Average feedback rating, or null without feedback.</summary>
    public decimal? AverageRating => _enrollments.Any(e => e.Rating.HasValue)
        ? Math.Round((decimal)_enrollments.Where(e => e.Rating.HasValue).Average(e => e.Rating!.Value), 1) : null;

    /// <summary>Number of people who gave feedback.</summary>
    public int FeedbackCount => _enrollments.Count(e => e.Rating.HasValue);

    /// <summary>Employees may sign up themselves today.</summary>
    public bool TakesSignUps(DateOnly today) => Status == TrainingProgramStatus.Open && AllowSelfEnrol && today < StartDate;

    /// <summary>The live (not withdrawn) enrolment of an employee, if any.</summary>
    public TrainingEnrollment? LiveEnrollmentOf(int employeeId) =>
        _enrollments.FirstOrDefault(e => e.EmployeeId == employeeId && e.Status != TrainingEnrollmentStatus.Withdrawn);

    /// <summary>Announces the program.</summary>
    public void Publish()
    {
        if (Status != TrainingProgramStatus.Draft) throw new DomainException(TrainingMessages.ActionNotAllowed);
        Status = TrainingProgramStatus.Open;
    }

    /// <summary>Marks the program as held; everyone still enrolled completed it.</summary>
    public void Complete(DateOnly today, DateTimeOffset at)
    {
        if (Status != TrainingProgramStatus.Open) throw new DomainException(TrainingMessages.ActionNotAllowed);
        if (today < StartDate) throw new DomainException(TrainingMessages.NotStartedYet);
        foreach (var e in _enrollments.Where(e => e.Status == TrainingEnrollmentStatus.Enrolled)) e.RecordOutcome(true, null, at);
        Status = TrainingProgramStatus.Completed;
        CompletedAt = at.ToUniversalTime();
    }

    /// <summary>Calls the program off.</summary>
    public void Cancel(string reason)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException(TrainingMessages.ReasonIsRequired);
        Status = TrainingProgramStatus.Cancelled;
        CancelReason = reason.Trim();
    }

    /// <summary>
    /// Gives seats to employees (company and eligibility checked by the caller). A withdrawn employee gets their seat back;
    /// anyone already enrolled is skipped. Returns the enrolments made.
    /// </summary>
    public IReadOnlyList<TrainingEnrollment> Enrol(IEnumerable<int> employeeIds, string? nominatedByName, DateTimeOffset at)
    {
        EnsureOpen();
        var wanted = employeeIds.Distinct().Where(id => LiveEnrollmentOf(id) == null).ToList();
        if (SeatsLeft is { } left && wanted.Count > left)
            throw new DomainException(left switch { 0 => TrainingMessages.ProgramIsFull, 1 => TrainingMessages.OneSeatLeft, _ => string.Format(TrainingMessages.NotEnoughSeatsFormat, left) });
        var made = new List<TrainingEnrollment>();
        foreach (var id in wanted)
        {
            var withdrawn = _enrollments.FirstOrDefault(e => e.EmployeeId == id);
            if (withdrawn != null) withdrawn.Rejoin(nominatedByName, at);
            else _enrollments.Add(withdrawn = TrainingEnrollment.Create(CompanyId, id, nominatedByName, at));
            made.Add(withdrawn);
        }
        return made;
    }

    /// <summary>Throws when the program is completed or cancelled.</summary>
    public void EnsureOpen()
    {
        if (!IsOpen) throw new DomainException(TrainingMessages.ProgramIsClosed);
    }
}
