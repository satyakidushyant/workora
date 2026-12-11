using Microsoft.Extensions.Logging;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Announcements.Commands;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Announcements.Handlers;

/// <summary>Posting, changing and deleting the active company's announcements (<c>announcements.manage</c>, checked by the endpoint).</summary>
public class AnnouncementCommandHandlers :
    IRequestHandler<CreateAnnouncementCommand, ApiResponse<AnnouncementDto>>,
    IRequestHandler<UpdateAnnouncementCommand, ApiResponse<AnnouncementDto>>,
    IRequestHandler<DeleteAnnouncementCommand, ApiResponse<bool>>
{
    private readonly IAnnouncementRepository _announcements;
    private readonly IGenericRepository<Branch> _branches;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<AnnouncementCommandHandlers> _logger;

    /// <summary>Initializes a new instance of the <see cref="AnnouncementCommandHandlers"/> class.</summary>
    public AnnouncementCommandHandlers(IAnnouncementRepository announcements, IGenericRepository<Branch> branches, IUserRepository users,
        ICurrentUserService currentUser, ITenantContext tenant, IUnitOfWork unitOfWork, IDateTimeProvider clock, ILogger<AnnouncementCommandHandlers> logger)
    {
        _announcements = announcements;
        _branches = branches;
        _users = users;
        _currentUser = currentUser;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private static ApiResponse<T> FieldFail<T>(string field, string message) => ApiResponse<T>.Fail(message, [new FieldError(field, message)]);

    /// <inheritdoc />
    public async Task<ApiResponse<AnnouncementDto>> Handle(CreateAnnouncementCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<AnnouncementDto>.Fail(AnnouncementMessages.NoCompany);
        var (branchOk, branchId) = await BranchAsync(request.BranchId, companyId, cancellationToken);
        if (!branchOk)
        {
            return FieldFail<AnnouncementDto>(nameof(request.BranchId), AnnouncementMessages.BranchNotFound);
        }

        var (userUuid, name) = await AuthorAsync(cancellationToken);
        var announcement = Announcement.Create(companyId, branchId, request.Title, request.Body, request.StartsOn, request.EndsOn,
            request.IsPinned, userUuid, name);
        await _announcements.AddAsync(announcement, cancellationToken);
        var saved = await SavedAsync(announcement, companyId, cancellationToken);
        _logger.LogInformation(AnnouncementLogMessages.Created, announcement.Id, companyId);
        return ApiResponse<AnnouncementDto>.Success(saved, AnnouncementMessages.Created);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AnnouncementDto>> Handle(UpdateAnnouncementCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<AnnouncementDto>.Fail(AnnouncementMessages.NoCompany);
        var announcement = await _announcements.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (announcement == null) return ApiResponse<AnnouncementDto>.Fail(AnnouncementMessages.NotFound);
        var (branchOk, branchId) = await BranchAsync(request.BranchId, companyId, cancellationToken);
        if (!branchOk)
        {
            return FieldFail<AnnouncementDto>(nameof(request.BranchId), AnnouncementMessages.BranchNotFound);
        }

        announcement.Update(branchId, request.Title, request.Body, request.StartsOn, request.EndsOn, request.IsPinned);
        return ApiResponse<AnnouncementDto>.Success(await SavedAsync(announcement, companyId, cancellationToken), AnnouncementMessages.Updated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteAnnouncementCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<bool>.Fail(AnnouncementMessages.NoCompany);
        var announcement = await _announcements.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (announcement == null) return ApiResponse<bool>.Fail(AnnouncementMessages.NotFound);

        announcement.Delete(_clock.UtcNow, _currentUser.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(AnnouncementLogMessages.Deleted, announcement.Id, companyId);
        return ApiResponse<bool>.Success(true, AnnouncementMessages.Deleted);
    }

    // Saves once, then reloads the announcement with its branch.
    private async Task<AnnouncementDto> SavedAsync(Announcement announcement, int companyId, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _announcements.GetWithBranchAsync(announcement.Uuid, companyId, cancellationToken) ?? announcement;
        return AnnouncementDto.From(saved, Today);
    }

    // The branch's internal id when it is one of the company's (null for company-wide); Ok is false otherwise.
    private async Task<(bool Ok, int? BranchId)> BranchAsync(Guid? branchUuid, int companyId, CancellationToken cancellationToken)
    {
        if (branchUuid is not Guid uuid) return (true, null);
        var branch = await _branches.GetFirstOrDefaultAsync(b => b.Uuid == uuid, cancellationToken);
        return branch != null && branch.CompanyId == companyId ? (true, branch.Id) : (false, null);
    }

    // The poster: their user uuid and name (the name is kept on the announcement, since the poster may not be an employee).
    private async Task<(Guid? Uuid, string Name)> AuthorAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid uuid) return (null, AnnouncementMessages.UnknownAuthor);
        var user = await _users.GetByUuidAsync(uuid, cancellationToken);
        var name = user == null ? string.Empty : $"{user.FirstName} {user.LastName}".Trim();
        return (uuid, name.Length == 0 ? AnnouncementMessages.UnknownAuthor : name);
    }
}
