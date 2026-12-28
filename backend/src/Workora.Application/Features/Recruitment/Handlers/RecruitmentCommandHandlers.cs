using System.Security.Cryptography;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.Common;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Handlers;

/// <summary>Handler for the recruitment commands of signed-in users.</summary>
public class RecruitmentCommandHandlers :
    IRequestHandler<CreateJobPostingCommand, ApiResponse<JobDetailDto>>,
    IRequestHandler<UpdateJobPostingCommand, ApiResponse<JobDetailDto>>,
    IRequestHandler<MoveJobPostingCommand, ApiResponse<JobDetailDto>>,
    IRequestHandler<AddCandidateCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<UpdateCandidateCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<MoveCandidateCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<AddCandidateNoteCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<ScheduleInterviewCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<RescheduleInterviewCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<CancelInterviewCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<SubmitInterviewFeedbackCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<CreateOfferCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<UpdateOfferCommand, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<MoveOfferCommand, ApiResponse<OfferLinkDto>>,
    IRequestHandler<HireCandidateCommand, ApiResponse<CandidateDetailDto>>
{
    private readonly IRecruitmentRepository _recruitment;
    private readonly IDepartmentRepository _departments;
    private readonly IDesignationRepository _designations;
    private readonly IEmployeeRepository _employees;
    private readonly ICompanyRepository _companies;
    private readonly IRecruitmentActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly ITokenService _tokens;
    private readonly IAppLinkBuilder _links;
    private readonly IEmailService _email;
    private readonly ISender _sender;
    private readonly ICompanySettings _settings;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public RecruitmentCommandHandlers(IRecruitmentRepository recruitment, IDepartmentRepository departments, IDesignationRepository designations,
        IEmployeeRepository employees, ICompanyRepository companies, IRecruitmentActorResolver actors, IDateTimeProvider clock, IUnitOfWork unitOfWork,
        ITenantContext tenant, ITokenService tokens, IAppLinkBuilder links, IEmailService email, ISender sender, ICompanySettings settings,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _settings = settings;
        _recruitment = recruitment;
        _departments = departments;
        _designations = designations;
        _employees = employees;
        _companies = companies;
        _actors = actors;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
        _tokens = tokens;
        _links = links;
        _email = email;
        _sender = sender;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static ApiResponse<CandidateDetailDto> CandidateNotFound() => ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.CandidateNotFound);

    private static ApiResponse<CandidateDetailDto> NotAllowed() => ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.ActionNotAllowed);

    private static string NameOf(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    // ---- job postings ----

    private async Task<ApiResponse<JobDetailDto>> JobSavedAsync(JobPosting job, RecruitmentActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _recruitment.GetJobAsync(job.Id, cancellationToken);
        var counts = await _recruitment.GetStageCountsAsync(new[] { job.Id }, cancellationToken);
        var candidates = await _recruitment.GetCandidatesForJobAsync(job.Id, cancellationToken);
        var now = _clock.UtcNow;
        return ApiResponse<JobDetailDto>.Success(new JobDetailDto(
            JobDto.From(saved!, StageCountsDto.From(counts.GetValueOrDefault(job.Id)), actor),
            await _ids.CandidateDtosAsync(candidates, actor, now, cancellationToken)), message);
    }

    private async Task<(string? Error, int DepartmentId)> CheckDepartmentAsync(Guid departmentId, int companyId, CancellationToken cancellationToken)
    {
        var department = await _departments.GetByUuidAsync(departmentId, cancellationToken);
        return department == null || department.CompanyId != companyId ? (RecruitmentMessages.ChooseDepartmentOfThisCompany, 0) : (null, department.Id);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<JobDetailDto>> Handle(CreateJobPostingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanEditJobs || companyId == null) return ApiResponse<JobDetailDto>.Fail(RecruitmentMessages.ActionNotAllowed);
        var (error, departmentId) = await CheckDepartmentAsync(request.DepartmentId, companyId.Value, cancellationToken);
        if (error != null)
            return FieldFail<JobDetailDto>(nameof(request.DepartmentId), error);

        var job = JobPosting.Create(companyId.Value, departmentId, request.Title, request.Description, request.Requirements,
            request.EmploymentType, request.Location, request.ExperienceYearsMin, request.ExperienceYearsMax,
            request.SalaryMin, request.SalaryMax, request.Openings, request.ClosingDate);
        await _recruitment.AddAsync(job, cancellationToken);
        return await JobSavedAsync(job, actor, RecruitmentMessages.JobPostingCreated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<JobDetailDto>> Handle(UpdateJobPostingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var job = await _recruitment.GetJobAsync(await _ids.IdOrNoMatchAsync<JobPosting>(request.Id, cancellationToken), cancellationToken);
        if (job == null) return ApiResponse<JobDetailDto>.Fail(RecruitmentMessages.JobPostingNotFound);
        if (!actor.Actions(job).Edit) return ApiResponse<JobDetailDto>.Fail(RecruitmentMessages.ActionNotAllowed);
        var (error, departmentId) = await CheckDepartmentAsync(request.DepartmentId, job.CompanyId, cancellationToken);
        if (error != null)
            return FieldFail<JobDetailDto>(nameof(request.DepartmentId), error);

        job.Update(departmentId, request.Title, request.Description, request.Requirements, request.EmploymentType, request.Location,
            request.ExperienceYearsMin, request.ExperienceYearsMax, request.SalaryMin, request.SalaryMax, request.Openings, request.ClosingDate);
        return await JobSavedAsync(job, actor, RecruitmentMessages.JobPostingUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<JobDetailDto>> Handle(MoveJobPostingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var job = await _recruitment.GetJobAsync(await _ids.IdOrNoMatchAsync<JobPosting>(request.Id, cancellationToken), cancellationToken);
        if (job == null) return ApiResponse<JobDetailDto>.Fail(RecruitmentMessages.JobPostingNotFound);

        var can = actor.Actions(job);
        var (allowed, apply, message) = request.Move switch
        {
            JobMove.Publish => (can.Publish, (Action)job.Publish, RecruitmentMessages.JobPostingPublished),
            JobMove.Hold => (can.Hold, job.Hold, RecruitmentMessages.JobPostingOnHold),
            JobMove.Close => (can.Close, job.Close, RecruitmentMessages.JobPostingClosed),
            _ => (can.Reopen, job.Reopen, RecruitmentMessages.JobPostingReopened)
        };
        if (!allowed) return ApiResponse<JobDetailDto>.Fail(RecruitmentMessages.ActionNotAllowed);
        apply();
        return await JobSavedAsync(job, actor, message, cancellationToken);
    }

    // ---- candidates ----

    private async Task<(Candidate? Candidate, RecruitmentActor Actor)> LoadAsync(Guid candidateId, CancellationToken cancellationToken) =>
        await LoadByKeyAsync(await _ids.IdOrNoMatchAsync<Candidate>(candidateId, cancellationToken), cancellationToken);

    private async Task<(Candidate? Candidate, RecruitmentActor Actor)> LoadByKeyAsync(int candidateId, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var candidate = await _recruitment.GetCandidateDetailAsync(candidateId, cancellationToken);
        return (candidate != null && actor.CanSee(candidate) ? candidate : null, actor);
    }

    private async Task<ApiResponse<CandidateDetailDto>> SavedAsync(Candidate candidate, RecruitmentActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _recruitment.GetCandidateDetailAsync(candidate.Id, cancellationToken);
        return ApiResponse<CandidateDetailDto>.Success(CandidateDetailDto.From(saved!, await _ids.FindUuidAsync<Employee>(saved!.EmployeeId, cancellationToken), actor, _clock.UtcNow), message);
    }

    private void Log(Candidate c, RecruitmentActor actor, string line) => c.AddNote(CandidateNoteKind.Activity, actor.UserId, actor.Name, line);

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(AddCandidateCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var job = await _recruitment.GetJobAsync(await _ids.IdOrNoMatchAsync<JobPosting>(request.JobPostingId, cancellationToken), cancellationToken);
        if (job == null) return FieldFail<CandidateDetailDto>("jobPostingId", RecruitmentMessages.JobPostingNotFound);
        if (!actor.CanManage) return NotAllowed();
        if (!job.IsOpen) return FieldFail<CandidateDetailDto>("jobPostingId", RecruitmentMessages.JobNotTakingCandidates);

        var email = EmailAddress.Create(request.Email);
        if (await _recruitment.EmailUsedForJobAsync(job.Id, email.Value, null, cancellationToken))
            return FieldFail<CandidateDetailDto>("email", RecruitmentMessages.CandidateAlreadyApplied);

        var candidate = Candidate.Create(job.CompanyId, job.Id, request.FirstName, request.LastName, email, request.Phone, request.Source, request.ResumeUrl, _clock.UtcNow);
        await _recruitment.AddCandidateAsync(candidate, cancellationToken);
        Log(candidate, actor, string.Format(RecruitmentMessages.AddedCandidateFormat, job.Title));
        return await SavedAsync(candidate, actor, RecruitmentMessages.CandidateAdded, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(UpdateCandidateCommand request, CancellationToken cancellationToken)
    {
        var (candidate, actor) = await LoadAsync(request.Id, cancellationToken);
        if (candidate == null) return CandidateNotFound();
        if (!actor.Actions(candidate).Edit) return NotAllowed();

        var email = EmailAddress.Create(request.Email);
        if (await _recruitment.EmailUsedForJobAsync(candidate.JobPostingId, email.Value, candidate.Id, cancellationToken))
            return FieldFail<CandidateDetailDto>("email", RecruitmentMessages.CandidateAlreadyApplied);
        candidate.UpdateDetails(request.FirstName, request.LastName, email, request.Phone, request.Source, request.ResumeUrl);
        return await SavedAsync(candidate, actor, RecruitmentMessages.CandidateUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(MoveCandidateCommand request, CancellationToken cancellationToken)
    {
        var (candidate, actor) = await LoadAsync(request.Id, cancellationToken);
        if (candidate == null) return CandidateNotFound();

        var can = actor.Actions(candidate);
        var now = _clock.UtcNow;
        var reason = request.Reason?.Trim();
        var (allowed, apply, line, message) = request.Move switch
        {
            CandidateMove.Screen => (can.Screen, (Action)candidate.Screen, RecruitmentMessages.MovedToScreening, RecruitmentMessages.CandidateMoved),
            CandidateMove.Shortlist => (can.Shortlist, candidate.Shortlist, RecruitmentMessages.Shortlisted, RecruitmentMessages.CandidateMoved),
            CandidateMove.Reject => (can.Reject, () => candidate.Reject(reason ?? string.Empty, now),
                string.Format(RecruitmentMessages.RejectedFormat, reason), RecruitmentMessages.CandidateRejected),
            CandidateMove.Withdraw => (can.Withdraw, () => candidate.Withdraw(reason, now),
                string.IsNullOrEmpty(reason) ? RecruitmentMessages.Withdrawn : string.Format(RecruitmentMessages.WithdrawnFormat, reason), RecruitmentMessages.CandidateWithdrawn),
            _ => (can.Reconsider, candidate.Reconsider, RecruitmentMessages.Reconsidered, RecruitmentMessages.CandidateMoved)
        };
        if (!allowed) return NotAllowed();
        apply();
        Log(candidate, actor, line);
        return await SavedAsync(candidate, actor, message, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(AddCandidateNoteCommand request, CancellationToken cancellationToken)
    {
        var (candidate, actor) = await LoadAsync(request.Id, cancellationToken);
        if (candidate == null) return CandidateNotFound();
        if (!actor.Actions(candidate).Note) return NotAllowed();
        candidate.AddNote(CandidateNoteKind.Note, actor.UserId, actor.Name, request.Body);
        return await SavedAsync(candidate, actor, RecruitmentMessages.NoteAdded, cancellationToken);
    }

    // ---- interviews ----

    private async Task<(Employee? Interviewer, string? Error)> CheckInterviewerAsync(Guid employeeId, Candidate candidate, CancellationToken cancellationToken)
    {
        var interviewer = await _employees.GetByUuidAsync(employeeId, cancellationToken);
        if (interviewer == null || interviewer.CompanyId != candidate.CompanyId) return (null, RecruitmentMessages.ChooseInterviewerOfThisCompany);
        if (interviewer.TerminationDate.HasValue && interviewer.TerminationDate.Value < Today) return (null, RecruitmentMessages.InterviewerHasLeft);
        return (interviewer, null);
    }

    private string? CheckWhen(DateTimeOffset scheduledAt) =>
        scheduledAt < _clock.UtcNow.AddDays(-RecruitmentLimits.InterviewMaxDaysBack) ? RecruitmentMessages.ScheduledTimeTooFarBack : null;

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(ScheduleInterviewCommand request, CancellationToken cancellationToken)
    {
        var (candidate, actor) = await LoadAsync(request.CandidateId, cancellationToken);
        if (candidate == null) return CandidateNotFound();
        if (!actor.Actions(candidate).Schedule) return NotAllowed();
        if (CheckWhen(request.ScheduledAt) is { } when) return FieldFail<CandidateDetailDto>("scheduledAt", when);
        var (interviewer, error) = await CheckInterviewerAsync(request.InterviewerEmployeeId, candidate, cancellationToken);
        if (interviewer == null) return FieldFail<CandidateDetailDto>("interviewerEmployeeId", error!);

        var interview = candidate.ScheduleInterview(interviewer.Id, request.ScheduledAt, request.LocationOrLink);
        Log(candidate, actor, string.Format(RecruitmentMessages.ScheduledRoundFormat, interview.Round, NameOf(interviewer)));
        return await SavedAsync(candidate, actor, RecruitmentMessages.InterviewScheduled, cancellationToken);
    }

    private async Task<(Candidate? Candidate, Interview? Interview, RecruitmentActor Actor)> LoadInterviewAsync(Guid interviewId, CancellationToken cancellationToken)
    {
        var candidateId = await _recruitment.GetCandidateIdOfInterviewAsync(await _ids.IdOrNoMatchAsync<Interview>(interviewId, cancellationToken), cancellationToken);
        var (candidate, actor) = await LoadByKeyAsync(candidateId ?? EntityIdResolverExtensions.NoMatch, cancellationToken);
        var interview = candidate?.Interviews.FirstOrDefault(i => i.Uuid == interviewId);
        return interview != null && actor.CanSee(interview) ? (candidate, interview, actor) : (null, null, actor);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(RescheduleInterviewCommand request, CancellationToken cancellationToken)
    {
        var (candidate, interview, actor) = await LoadInterviewAsync(request.Id, cancellationToken);
        if (candidate == null || interview == null) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.InterviewNotFound);
        if (!actor.Actions(interview).Reschedule) return NotAllowed();
        if (CheckWhen(request.ScheduledAt) is { } when) return FieldFail<CandidateDetailDto>("scheduledAt", when);
        var (interviewer, error) = await CheckInterviewerAsync(request.InterviewerEmployeeId, candidate, cancellationToken);
        if (interviewer == null) return FieldFail<CandidateDetailDto>("interviewerEmployeeId", error!);

        interview.Reschedule(interviewer.Id, request.ScheduledAt, request.LocationOrLink);
        Log(candidate, actor, string.Format(RecruitmentMessages.RescheduledRoundFormat, interview.Round));
        return await SavedAsync(candidate, actor, RecruitmentMessages.InterviewRescheduled, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(CancelInterviewCommand request, CancellationToken cancellationToken)
    {
        var (candidate, interview, actor) = await LoadInterviewAsync(request.Id, cancellationToken);
        if (candidate == null || interview == null) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.InterviewNotFound);
        if (!actor.Actions(interview).Cancel) return NotAllowed();
        interview.Cancel();
        Log(candidate, actor, string.Format(RecruitmentMessages.CancelledRoundFormat, interview.Round));
        return await SavedAsync(candidate, actor, RecruitmentMessages.InterviewCancelled, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(SubmitInterviewFeedbackCommand request, CancellationToken cancellationToken)
    {
        var (candidate, interview, actor) = await LoadInterviewAsync(request.Id, cancellationToken);
        if (candidate == null || interview == null) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.InterviewNotFound);
        if (!actor.Actions(interview).Feedback) return NotAllowed();
        interview.SubmitFeedback(request.Result, request.Rating, request.Feedback, _clock.UtcNow);
        Log(candidate, actor, string.Format(RecruitmentMessages.FeedbackRoundFormat, interview.Round, request.Result));
        return await SavedAsync(candidate, actor, RecruitmentMessages.InterviewFeedbackSubmitted, cancellationToken);
    }

    // ---- offers ----

    private async Task<(string? Field, int DesignationId)> CheckOfferAsync(Guid designationId, DateOnly joiningDate, CancellationToken cancellationToken)
    {
        if (joiningDate < Today) return ("joiningDate", 0);
        var designation = await _designations.GetByUuidAsync(designationId, cancellationToken);
        return designation == null ? ("DesignationId", 0) : (null, designation.Id);
    }

    private static ApiResponse<CandidateDetailDto> OfferFieldFail(string field) =>
        FieldFail<CandidateDetailDto>(field, field == "joiningDate" ? RecruitmentMessages.JoiningDateCannotBeInPast : RecruitmentMessages.ChooseDesignation);

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(CreateOfferCommand request, CancellationToken cancellationToken)
    {
        var (candidate, actor) = await LoadAsync(request.CandidateId, cancellationToken);
        if (candidate == null) return CandidateNotFound();
        if (!actor.CanOffer) return NotAllowed();
        if (candidate.LiveOffer != null) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.CandidateHasLiveOffer);
        if (!actor.Actions(candidate).Offer) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.CandidateNotReadyForOffer);
        var (field, designationId) = await CheckOfferAsync(request.DesignationId, request.JoiningDate, cancellationToken);
        if (field != null) return OfferFieldFail(field);

        candidate.DraftOffer(designationId, request.OfferedSalary, request.JoiningDate, request.Notes);
        Log(candidate, actor, RecruitmentMessages.DraftedOffer);
        return await SavedAsync(candidate, actor, RecruitmentMessages.OfferCreated, cancellationToken);
    }

    private async Task<(Candidate? Candidate, JobOffer? Offer, RecruitmentActor Actor)> LoadOfferAsync(Guid offerId, CancellationToken cancellationToken)
    {
        var candidateId = await _recruitment.GetCandidateIdOfOfferAsync(await _ids.IdOrNoMatchAsync<JobOffer>(offerId, cancellationToken), cancellationToken);
        var (candidate, actor) = await LoadByKeyAsync(candidateId ?? EntityIdResolverExtensions.NoMatch, cancellationToken);
        var offer = actor.SeesOffers ? candidate?.Offers.FirstOrDefault(o => o.Uuid == offerId) : null;
        return offer != null ? (candidate, offer, actor) : (null, null, actor);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(UpdateOfferCommand request, CancellationToken cancellationToken)
    {
        var (candidate, offer, actor) = await LoadOfferAsync(request.Id, cancellationToken);
        if (candidate == null || offer == null) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.OfferNotFound);
        if (!actor.Actions(offer).Edit) return NotAllowed();
        var (field, designationId) = await CheckOfferAsync(request.DesignationId, request.JoiningDate, cancellationToken);
        if (field != null) return OfferFieldFail(field);
        offer.Update(designationId, request.OfferedSalary, request.JoiningDate, request.Notes);
        return await SavedAsync(candidate, actor, RecruitmentMessages.OfferUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OfferLinkDto>> Handle(MoveOfferCommand request, CancellationToken cancellationToken)
    {
        var (candidate, offer, actor) = await LoadOfferAsync(request.Id, cancellationToken);
        if (candidate == null || offer == null) return ApiResponse<OfferLinkDto>.Fail(RecruitmentMessages.OfferNotFound);

        var can = actor.Actions(offer);
        var now = _clock.UtcNow;
        string? link = null;
        DateTimeOffset? expiresAt = null;
        string message;
        switch (request.Move)
        {
            case OfferMove.Send or OfferMove.Resend:
                var sending = request.Move == OfferMove.Send;
                if (!(sending ? can.Send : can.Resend)) return ApiResponse<OfferLinkDto>.Fail(RecruitmentMessages.ActionNotAllowed);
                if (sending && offer.JoiningDate < Today)
                    return FieldFail<OfferLinkDto>("joiningDate", RecruitmentMessages.JoiningDateCannotBeInPast);
                // Only the hash is kept; the link exists in this response and the candidate's email.
                var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(RecruitmentLimits.OfferTokenBytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                expiresAt = now.AddDays((double)await _settings.GetAsync(candidate.CompanyId, CompanySettingCatalog.OfferLinkDays, cancellationToken));
                if (sending)
                {
                    var company = await _companies.GetByIdAsync(candidate.CompanyId, cancellationToken);
                    candidate.SendOffer(offer, _tokens.HashToken(raw), expiresAt.Value, now, OfferLetterTerms.Of(offer, company));
                }
                else offer.Resend(_tokens.HashToken(raw), expiresAt.Value, now);
                link = _links.OfferLetter(raw);
                Log(candidate, actor, sending ? RecruitmentMessages.SentOffer : RecruitmentMessages.ResentOffer);
                message = sending ? RecruitmentMessages.OfferSent : RecruitmentMessages.OfferResent;
                break;
            default:
                if (!can.Withdraw) return ApiResponse<OfferLinkDto>.Fail(RecruitmentMessages.ActionNotAllowed);
                candidate.WithdrawOffer(offer, now);
                Log(candidate, actor, RecruitmentMessages.WithdrewOffer);
                message = RecruitmentMessages.OfferWithdrawn;
                break;
        }

        var saved = await SavedAsync(candidate, actor, message, cancellationToken);
        if (link != null)
        {
            await _email.SendOfferLetterEmailAsync(candidate.CompanyId, candidate.Email.Value, candidate.FullName, link, expiresAt!.Value, cancellationToken);
        }
        return ApiResponse<OfferLinkDto>.Success(new OfferLinkDto(saved.Data!, link, expiresAt), message);
    }

    // ---- hiring ----

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(HireCandidateCommand request, CancellationToken cancellationToken)
    {
        var (candidate, actor) = await LoadAsync(request.Id, cancellationToken);
        if (candidate == null) return CandidateNotFound();
        if (!actor.CanOffer) return NotAllowed();
        if (!actor.Actions(candidate).Hire) return ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.NoAcceptedOffer);
        var offer = candidate.LiveOffer!;
        if (offer.DesignationId is not int designationId) return FieldFail<CandidateDetailDto>("DesignationId", RecruitmentMessages.ChooseDesignation);

        // The employee is created the usual way: same checks, employee code and seat cap (FR-14.5). It takes uuids.
        var departmentUuid = (await _ids.FindUuidsAsync<Department>([candidate.JobPosting.DepartmentId], cancellationToken)).GetValueOrDefault(candidate.JobPosting.DepartmentId);
        var designationUuid = (await _ids.FindUuidsAsync<Designation>([designationId], cancellationToken)).GetValueOrDefault(designationId);
        var created = await _sender.Send(new CreateEmployeeCommand(
            candidate.FirstName, candidate.LastName, candidate.Email.Value, candidate.Phone, request.NationalId, request.DateOfBirth,
            request.Gender, request.MaritalStatus, offer.JoiningDate, departmentUuid, designationUuid, request.BranchId,
            request.ManagerId, request.EmploymentType ?? candidate.JobPosting.EmploymentType, request.Address), cancellationToken);
        if (!created.IsSuccess || created.Data == null)
            return ApiResponse<CandidateDetailDto>.Fail(created.Message ?? RecruitmentMessages.ActionNotAllowed, created.Errors, created.ErrorCode);

        candidate.Hire(await _ids.RequireIdAsync<Employee>(created.Data.Id, cancellationToken), _clock.UtcNow);
        Log(candidate, actor, string.Format(RecruitmentMessages.HiredAsFormat, created.Data.EmployeeCode));
        return await SavedAsync(candidate, actor, RecruitmentMessages.CandidateHired, cancellationToken);
    }
}
