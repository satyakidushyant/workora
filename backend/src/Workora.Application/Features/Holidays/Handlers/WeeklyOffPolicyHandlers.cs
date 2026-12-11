using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Queries;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Handlers;

/// <summary>
/// Handlers for weekly-off policies and their branches (FR-12.1).
/// </summary>
public class WeeklyOffPolicyHandlers :
    IRequestHandler<GetWeeklyOffPoliciesQuery, ApiResponse<WeeklyOffPoliciesDto>>,
    IRequestHandler<CreateWeeklyOffPolicyCommand, ApiResponse<WeeklyOffPolicyDto>>,
    IRequestHandler<UpdateWeeklyOffPolicyCommand, ApiResponse<WeeklyOffPolicyDto>>,
    IRequestHandler<DeleteWeeklyOffPolicyCommand, ApiResponse<bool>>
{
    private readonly IWeeklyOffPolicyRepository _policies;
    private readonly IGenericRepository<SystemSetting> _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeeklyOffPolicyHandlers"/> class.
    /// </summary>
    public WeeklyOffPolicyHandlers(IWeeklyOffPolicyRepository policies, IGenericRepository<SystemSetting> settings, IUnitOfWork unitOfWork, ITenantContext tenant)
    {
        _policies = policies;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
    }

    /// <summary>The policy as returned to the client.</summary>
    public static WeeklyOffPolicyDto ToDto(WeeklyOffPolicy policy, IEnumerable<Branch> branches)
    {
        var days = WeeklyOff.Parse(policy.Days);
        return new WeeklyOffPolicyDto(policy.Uuid, policy.Name, days.Days, days.AlternateSaturdays,
            branches.OrderBy(b => b.Name).Select(b => new WeeklyOffPolicyBranchDto(b.Uuid, b.Name)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<WeeklyOffPoliciesDto>> Handle(GetWeeklyOffPoliciesQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId == null) return ApiResponse<WeeklyOffPoliciesDto>.Fail(HolidayMessages.NoCompany);

        var company = await WeeklyOffResolver.ResolveAsync(_settings, _policies, companyId.Value, null, cancellationToken);
        var policies = await _policies.GetByCompanyAsync(companyId.Value, cancellationToken);
        return ApiResponse<WeeklyOffPoliciesDto>.Success(new WeeklyOffPoliciesDto(
            WeeklyOffResolver.ToDto(company), policies.Select(p => ToDto(p, p.Branches)).ToList()));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<WeeklyOffPolicyDto>> Handle(CreateWeeklyOffPolicyCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        if (companyId == null) return ApiResponse<WeeklyOffPolicyDto>.Fail(HolidayMessages.NoCompany);
        if (await _policies.IsNameTakenAsync(companyId.Value, request.Name, null, cancellationToken))
        {
            return ApiResponse<WeeklyOffPolicyDto>.Fail(HolidayMessages.PolicyNameTaken, [new FieldError("Name", HolidayMessages.PolicyNameTaken)]);
        }

        var branches = await _policies.GetBranchesForAssignmentAsync(companyId.Value, cancellationToken);
        var chosen = Chosen(branches, request.BranchIds);
        if (chosen == null)
        {
            return ApiResponse<WeeklyOffPolicyDto>.Fail(HolidayMessages.PolicyBranchesInvalid, [new FieldError("BranchIds", HolidayMessages.PolicyBranchesInvalid)]);
        }

        var policy = WeeklyOffPolicy.Create(companyId.Value, request.Name, WeeklyOff.Format(request.Days, request.AlternateSaturdays));
        await _policies.AddAsync(policy, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var branch in chosen)
        {
            branch.AssignWeeklyOffPolicy(policy.Id);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<WeeklyOffPolicyDto>.Success(ToDto(policy, chosen), HolidayMessages.PolicyCreated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<WeeklyOffPolicyDto>> Handle(UpdateWeeklyOffPolicyCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        var policy = await _policies.GetByUuidAsync(request.Id, cancellationToken);
        if (companyId == null || policy == null || policy.CompanyId != companyId)
        {
            return ApiResponse<WeeklyOffPolicyDto>.Fail(HolidayMessages.PolicyNotFound);
        }

        if (await _policies.IsNameTakenAsync(companyId.Value, request.Name, policy.Id, cancellationToken))
        {
            return ApiResponse<WeeklyOffPolicyDto>.Fail(HolidayMessages.PolicyNameTaken, [new FieldError("Name", HolidayMessages.PolicyNameTaken)]);
        }

        var branches = await _policies.GetBranchesForAssignmentAsync(companyId.Value, cancellationToken);
        var chosen = Chosen(branches, request.BranchIds);
        if (chosen == null)
        {
            return ApiResponse<WeeklyOffPolicyDto>.Fail(HolidayMessages.PolicyBranchesInvalid, [new FieldError("BranchIds", HolidayMessages.PolicyBranchesInvalid)]);
        }

        policy.Update(request.Name, WeeklyOff.Format(request.Days, request.AlternateSaturdays));
        foreach (var branch in branches.Where(b => b.WeeklyOffPolicyId == policy.Id && !chosen.Contains(b)))
        {
            branch.AssignWeeklyOffPolicy(null);
        }

        foreach (var branch in chosen)
        {
            branch.AssignWeeklyOffPolicy(policy.Id);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<WeeklyOffPolicyDto>.Success(ToDto(policy, chosen), HolidayMessages.PolicyUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteWeeklyOffPolicyCommand request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId();
        var policy = await _policies.GetByUuidAsync(request.Id, cancellationToken);
        if (companyId == null || policy == null || policy.CompanyId != companyId)
        {
            return ApiResponse<bool>.Fail(HolidayMessages.PolicyNotFound);
        }

        foreach (var branch in (await _policies.GetBranchesForAssignmentAsync(companyId.Value, cancellationToken)).Where(b => b.WeeklyOffPolicyId == policy.Id))
        {
            branch.AssignWeeklyOffPolicy(null);
        }

        _policies.Remove(policy);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, HolidayMessages.PolicyDeleted);
    }

    // The company's branches with the given ids, or null when one is not the company's.
    private static List<Branch>? Chosen(IReadOnlyList<Branch> branches, IReadOnlyList<Guid>? ids)
    {
        var wanted = (ids ?? []).ToHashSet();
        var chosen = branches.Where(b => wanted.Contains(b.Uuid)).ToList();
        return chosen.Count == wanted.Count ? chosen : null;
    }
}
