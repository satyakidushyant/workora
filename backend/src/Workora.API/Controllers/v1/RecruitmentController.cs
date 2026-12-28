using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Recruitment: job postings, candidates, interview rounds, offers and hiring.
/// </summary>
[ApiController]
[Route("api/v1/recruitment")]
[RequiresModule(ModuleCodes.Recruitment)]
public class RecruitmentController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecruitmentController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public RecruitmentController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Job postings
    /// <summary>
    /// Lists the company's job postings with candidate counts and the headline numbers.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of job postings and the counts.</returns>
    [HttpGet("jobs")]
    [Authorize(Policy = PolicyNames.Recruitment.View)]
    public async Task<ApiResponse<JobPageDto>> GetJobs([FromQuery] GetJobPostingsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets a job posting with all its candidates.
    /// </summary>
    /// <param name="id">The job posting ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpGet("jobs/{id:guid}")]
    [Authorize(Policy = PolicyNames.Recruitment.View)]
    public async Task<ApiResponse<JobDetailDto>> GetJob(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetJobPostingQuery(id), cancellationToken);

    /// <summary>
    /// Creates a draft job posting in the active company.
    /// </summary>
    /// <param name="body">The job details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpPost("jobs")]
    [Authorize(Policy = PolicyNames.Recruitment.Create)]
    public async Task<ApiResponse<JobDetailDto>> CreateJob([FromBody] JobPostingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateJobPostingCommand(body.DepartmentId, body.Title, body.Description, body.Requirements, body.EmploymentType, body.Location, body.ExperienceYearsMin, body.ExperienceYearsMax, body.SalaryMin, body.SalaryMax, body.Openings, body.ClosingDate), cancellationToken);

    /// <summary>
    /// Changes a job posting that is not closed.
    /// </summary>
    /// <param name="id">The job posting ID.</param>
    /// <param name="body">The job details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpPut("jobs/{id:guid}")]
    [Authorize(Policy = PolicyNames.Recruitment.Create)]
    public async Task<ApiResponse<JobDetailDto>> UpdateJob(Guid id, [FromBody] JobPostingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateJobPostingCommand(id, body.DepartmentId, body.Title, body.Description, body.Requirements, body.EmploymentType, body.Location, body.ExperienceYearsMin, body.ExperienceYearsMax, body.SalaryMin, body.SalaryMax, body.Openings, body.ClosingDate), cancellationToken);

    /// <summary>
    /// Opens a draft or a job posting on hold for candidates.
    /// </summary>
    /// <param name="id">The job posting ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpPost("jobs/{id:guid}/publish")]
    [Authorize(Policy = PolicyNames.Recruitment.Create)]
    public async Task<ApiResponse<JobDetailDto>> PublishJob(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveJobPostingCommand(id, JobMove.Publish), cancellationToken);

    /// <summary>
    /// Puts an open job posting on hold.
    /// </summary>
    /// <param name="id">The job posting ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpPost("jobs/{id:guid}/hold")]
    [Authorize(Policy = PolicyNames.Recruitment.Create)]
    public async Task<ApiResponse<JobDetailDto>> HoldJob(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveJobPostingCommand(id, JobMove.Hold), cancellationToken);

    /// <summary>
    /// Closes a job posting.
    /// </summary>
    /// <param name="id">The job posting ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpPost("jobs/{id:guid}/close")]
    [Authorize(Policy = PolicyNames.Recruitment.Create)]
    public async Task<ApiResponse<JobDetailDto>> CloseJob(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveJobPostingCommand(id, JobMove.Close), cancellationToken);

    /// <summary>
    /// Reopens a closed job posting.
    /// </summary>
    /// <param name="id">The job posting ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the job posting and its candidates.</returns>
    [HttpPost("jobs/{id:guid}/reopen")]
    [Authorize(Policy = PolicyNames.Recruitment.Create)]
    public async Task<ApiResponse<JobDetailDto>> ReopenJob(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveJobPostingCommand(id, JobMove.Reopen), cancellationToken);

    #endregion

    #region Candidates
    /// <summary>
    /// Lists the company's candidates.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of candidates.</returns>
    [HttpGet("candidates")]
    [Authorize(Policy = PolicyNames.Recruitment.View)]
    public async Task<ApiResponse<CandidatePageDto>> GetCandidates([FromQuery] GetCandidatesQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets a candidate; interviewers see only their own rounds, and no offers or timeline.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpGet("candidates/{id:guid}")]
    [Authorize]
    public async Task<ApiResponse<CandidateDetailDto>> GetCandidate(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCandidateQuery(id), cancellationToken);

    /// <summary>
    /// Adds a candidate to an open job posting.
    /// </summary>
    /// <param name="command">The job posting and the candidate details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> AddCandidate([FromBody] AddCandidateCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes a candidate's details.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">The candidate details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPut("candidates/{id:guid}")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> UpdateCandidate(Guid id, [FromBody] CandidateRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateCandidateCommand(id, body.FirstName, body.LastName, body.Email, body.Phone, body.Source, body.ResumeUrl), cancellationToken);

    /// <summary>
    /// Moves a new candidate to screening.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">Not used.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/screen")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> ScreenCandidate(Guid id, [FromBody] CandidateMoveRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveCandidateCommand(id, CandidateMove.Screen, body?.Reason), cancellationToken);

    /// <summary>
    /// Shortlists a candidate for interviews.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">Not used.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/shortlist")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> ShortlistCandidate(Guid id, [FromBody] CandidateMoveRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveCandidateCommand(id, CandidateMove.Shortlist, body?.Reason), cancellationToken);

    /// <summary>
    /// Rejects a candidate; a draft or sent offer is withdrawn.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">The reason (required).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> RejectCandidate(Guid id, [FromBody] CandidateMoveRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveCandidateCommand(id, CandidateMove.Reject, body?.Reason), cancellationToken);

    /// <summary>
    /// Records that the candidate withdrew; a draft or sent offer is withdrawn.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">The reason (optional).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/withdraw")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> WithdrawCandidate(Guid id, [FromBody] CandidateMoveRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveCandidateCommand(id, CandidateMove.Withdraw, body?.Reason), cancellationToken);

    /// <summary>
    /// Brings a rejected or withdrawn candidate back to screening.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">Not used.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/reconsider")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> ReconsiderCandidate(Guid id, [FromBody] CandidateMoveRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveCandidateCommand(id, CandidateMove.Reconsider, body?.Reason), cancellationToken);

    /// <summary>
    /// Adds a note to a candidate's timeline.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">The note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/notes")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> AddNote(Guid id, [FromBody] CandidateNoteRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddCandidateNoteCommand(id, body.Body), cancellationToken);

    /// <summary>
    /// Creates the employee record of a candidate who accepted their offer (seat-checked).
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">What the employee record needs beyond the candidate and the offer.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/hire")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<CandidateDetailDto>> Hire(Guid id, [FromBody] HireCandidateRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new HireCandidateCommand(id, body.BranchId, body.ManagerId, body.EmploymentType, body.NationalId, body.DateOfBirth, body.Gender, body.MaritalStatus, body.Address), cancellationToken);

    #endregion

    #region Interviews
    /// <summary>
    /// Lists the rounds given to the caller: scheduled first, then the ones they have done.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's interview rounds.</returns>
    [HttpGet("interviews/me")]
    [Authorize(Policy = PolicyNames.Recruitment.Interview)]
    public async Task<ApiResponse<IReadOnlyList<MyInterviewDto>>> GetMyInterviews(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyInterviewsQuery(), cancellationToken);

    /// <summary>
    /// Schedules the next interview round of a candidate.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">The interviewer, time and place.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/interviews")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> ScheduleInterview(Guid id, [FromBody] InterviewRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ScheduleInterviewCommand(id, body.InterviewerEmployeeId, body.ScheduledAt, body.LocationOrLink), cancellationToken);

    /// <summary>
    /// Moves a scheduled round to another time, place or interviewer.
    /// </summary>
    /// <param name="id">The interview ID.</param>
    /// <param name="body">The interviewer, time and place.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPut("interviews/{id:guid}")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> RescheduleInterview(Guid id, [FromBody] InterviewRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RescheduleInterviewCommand(id, body.InterviewerEmployeeId, body.ScheduledAt, body.LocationOrLink), cancellationToken);

    /// <summary>
    /// Cancels a scheduled round.
    /// </summary>
    /// <param name="id">The interview ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("interviews/{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Recruitment.Manage)]
    public async Task<ApiResponse<CandidateDetailDto>> CancelInterview(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelInterviewCommand(id), cancellationToken);

    /// <summary>
    /// Records the interviewer's verdict, rating and feedback on their round.
    /// </summary>
    /// <param name="id">The interview ID.</param>
    /// <param name="body">The result, rating and feedback.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("interviews/{id:guid}/feedback")]
    [Authorize(Policy = PolicyNames.Recruitment.Interview)]
    public async Task<ApiResponse<CandidateDetailDto>> SubmitFeedback(Guid id, [FromBody] InterviewFeedbackRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SubmitInterviewFeedbackCommand(id, body.Result, body.Rating, body.Feedback), cancellationToken);

    #endregion

    #region Offers
    /// <summary>
    /// Lists the company's offers with their status.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of offers.</returns>
    [HttpGet("offers")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<OfferPageDto>> GetOffers([FromQuery] GetOffersQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Downloads an offer's letter as a PDF, drafts included.
    /// </summary>
    /// <param name="id">The offer.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The PDF, or an API response saying why not.</returns>
    [HttpGet("offers/{id:guid}/pdf")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<IActionResult> DownloadOfferPdf(Guid id, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadOfferPdfQuery(id), cancellationToken));

    /// <summary>
    /// Drafts an offer for a candidate in interviews.
    /// </summary>
    /// <param name="id">The candidate ID.</param>
    /// <param name="body">The designation, salary, joining date and notes.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPost("candidates/{id:guid}/offers")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<CandidateDetailDto>> CreateOffer(Guid id, [FromBody] OfferRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateOfferCommand(id, body.DesignationId, body.OfferedSalary, body.JoiningDate, body.Notes), cancellationToken);

    /// <summary>
    /// Changes a draft offer.
    /// </summary>
    /// <param name="id">The offer ID.</param>
    /// <param name="body">The designation, salary, joining date and notes.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, their rounds, offers and timeline.</returns>
    [HttpPut("offers/{id:guid}")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<CandidateDetailDto>> UpdateOffer(Guid id, [FromBody] OfferRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateOfferCommand(id, body.DesignationId, body.OfferedSalary, body.JoiningDate, body.Notes), cancellationToken);

    /// <summary>
    /// Sends a draft offer to the candidate with a link valid for 7 days.
    /// </summary>
    /// <param name="id">The offer ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, and the new link when the offer was sent.</returns>
    [HttpPost("offers/{id:guid}/send")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<OfferLinkDto>> SendOffer(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOfferCommand(id, OfferMove.Send), cancellationToken);

    /// <summary>
    /// Sends a sent offer again with a new link; the old link stops working.
    /// </summary>
    /// <param name="id">The offer ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, and the new link when the offer was sent.</returns>
    [HttpPost("offers/{id:guid}/resend")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<OfferLinkDto>> ResendOffer(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOfferCommand(id, OfferMove.Resend), cancellationToken);

    /// <summary>
    /// Withdraws a draft or sent offer.
    /// </summary>
    /// <param name="id">The offer ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the candidate, and the new link when the offer was sent.</returns>
    [HttpPost("offers/{id:guid}/withdraw")]
    [Authorize(Policy = PolicyNames.Recruitment.Offer)]
    public async Task<ApiResponse<OfferLinkDto>> WithdrawOffer(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveOfferCommand(id, OfferMove.Withdraw), cancellationToken);

    #endregion
}
