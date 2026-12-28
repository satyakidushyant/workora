using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Payheads.Commands;
using Workora.Application.Features.Payheads.Common;
using Workora.Application.Features.Payheads.DTOs;
using Workora.Application.Features.Payheads.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payheads.Handlers;

/// <summary>
/// Handler for the active company's payheads. The company is always the active one, never taken from the request; a payhead of
/// another company is not found.
/// </summary>
public class PayheadHandlers :
    IRequestHandler<GetPayheadsQuery, ApiResponse<PayheadListDto>>,
    IRequestHandler<CreatePayheadCommand, ApiResponse<PayheadDto>>,
    IRequestHandler<UpdatePayheadCommand, ApiResponse<PayheadDto>>,
    IRequestHandler<SetPayheadActiveCommand, ApiResponse<PayheadDto>>,
    IRequestHandler<DeletePayheadCommand, ApiResponse<bool>>,
    IRequestHandler<AddDefaultPayheadsCommand, ApiResponse<PayheadListDto>>
{
    private readonly IPayheadRepository _payheads;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the handler.</summary>
    public PayheadHandlers(IPayheadRepository payheads, IUnitOfWork unitOfWork, ITenantContext tenant, ICurrentUserService currentUser)
    {
        _payheads = payheads;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
        _currentUser = currentUser;
    }

    /// <summary>The active company, or null when there is none.</summary>
    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private bool CanManage => _currentUser.HasPermission(PolicyNames.Payroll.Manage);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static PayheadFields Fields(IPayheadFields c, bool isTaxable) =>
        new(PayheadRules.Normalize(c.Code), (c.Name ?? string.Empty).Trim(), c.Type, c.Category, c.CalculationType,
            c.CalculationType == CalculationType.Formula ? 0m : c.DefaultValue, isTaxable, c.CalculationType == CalculationType.Formula ? c.Formula?.Trim() : null,
            c.Type == ComponentType.Earning && (c.IsPfWage ?? false),
            c.Type == ComponentType.Earning && (c.IsEsiWage ?? Payhead.UsualEsiWage(c.Type, c.Category)));

    private PayheadListDto List(int companyId, List<Payhead> all, IReadOnlyDictionary<string, int> usage) =>
        new(all.OrderBy(p => p.Type).ThenBy(p => p.Category).ThenBy(p => p.Name)
                .Select(p => PayheadDto.From(p, PayheadRules.UsedIn(usage, p.Code), CanManage)).ToList(),
            CanManage,
            PayheadDefaults.All.Count(d => all.All(p => p.Code != d.Code)));

    /// <summary>The company's payheads, their use and the one asked for.</summary>
    private async Task<(List<Payhead> All, Dictionary<string, int> Usage, Payhead? Payhead, string? Error)> LoadAsync(Guid? id, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return (new(), new(), null, PayheadMessages.NoCompany);
        var all = await _payheads.GetForCompanyAsync(companyId.Value, cancellationToken);
        var usage = await _payheads.GetStructureUsageAsync(companyId.Value, cancellationToken);
        if (id == null) return (all, usage, null, null);
        var payhead = all.FirstOrDefault(p => p.Uuid == id);
        return (all, usage, payhead, payhead == null ? PayheadMessages.NotFound : null);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayheadListDto>> Handle(GetPayheadsQuery request, CancellationToken cancellationToken)
    {
        var (all, usage, _, error) = await LoadAsync(null, cancellationToken);
        return error != null
            ? ApiResponse<PayheadListDto>.Fail(error)
            : ApiResponse<PayheadListDto>.Success(List(ActiveCompanyId()!.Value, all, usage), PayheadMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayheadDto>> Handle(CreatePayheadCommand request, CancellationToken cancellationToken)
    {
        var (all, _, _, error) = await LoadAsync(null, cancellationToken);
        if (error != null) return ApiResponse<PayheadDto>.Fail(error);
        var f = Fields(request, request.IsTaxable);
        var problem = PayheadRules.Check(all, f, null);
        if (problem != null) return FieldFail<PayheadDto>(problem.Field, problem.Message);

        var payhead = Payhead.Create(ActiveCompanyId()!.Value, f.Code, f.Name, f.Type, f.Category, f.CalculationType, f.DefaultValue, f.IsTaxable, f.Formula, f.IsPfWage, f.IsEsiWage);
        await _payheads.AddAsync(payhead, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayheadDto>.Success(PayheadDto.From(payhead, 0, CanManage), PayheadMessages.Created);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayheadDto>> Handle(UpdatePayheadCommand request, CancellationToken cancellationToken)
    {
        var (all, usage, payhead, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<PayheadDto>.Fail(error);
        var f = Fields(request, request.IsTaxable);
        var usedIn = PayheadRules.UsedIn(usage, payhead!.Code);
        if (f.Code != payhead.Code && usedIn > 0) return FieldFail<PayheadDto>("code", string.Format(PayheadMessages.CodeInUseFormat, usedIn));
        var problem = PayheadRules.Check(all, f, payhead.Id);
        if (problem != null) return FieldFail<PayheadDto>(problem.Field, problem.Message);

        payhead.Update(f.Code, f.Name, f.Type, f.Category, f.CalculationType, f.DefaultValue, f.IsTaxable, f.Formula, f.IsPfWage, f.IsEsiWage);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayheadDto>.Success(PayheadDto.From(payhead, usedIn, CanManage), PayheadMessages.Updated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayheadDto>> Handle(SetPayheadActiveCommand request, CancellationToken cancellationToken)
    {
        var (_, usage, payhead, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<PayheadDto>.Fail(error);
        payhead!.SetActive(request.IsActive);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayheadDto>.Success(PayheadDto.From(payhead, PayheadRules.UsedIn(usage, payhead.Code), CanManage),
            request.IsActive ? PayheadMessages.Activated : PayheadMessages.Deactivated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeletePayheadCommand request, CancellationToken cancellationToken)
    {
        var (_, usage, payhead, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<bool>.Fail(error);
        var usedIn = PayheadRules.UsedIn(usage, payhead!.Code);
        if (usedIn > 0) return ApiResponse<bool>.Fail(string.Format(PayheadMessages.InUseFormat, payhead.Name, usedIn));
        _payheads.Remove(payhead);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, PayheadMessages.Deleted);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayheadListDto>> Handle(AddDefaultPayheadsCommand request, CancellationToken cancellationToken)
    {
        var (all, usage, _, error) = await LoadAsync(null, cancellationToken);
        if (error != null) return ApiResponse<PayheadListDto>.Fail(error);
        var companyId = ActiveCompanyId()!.Value;

        // A usual payhead is skipped when its code or its name is already taken.
        var added = 0;
        foreach (var d in PayheadDefaults.All)
        {
            if (PayheadRules.Check(all, d, null) != null) continue;
            var payhead = Payhead.Create(companyId, d.Code, d.Name, d.Type, d.Category, d.CalculationType, d.DefaultValue, d.IsTaxable, d.Formula, d.IsPfWage, d.IsEsiWage);
            await _payheads.AddAsync(payhead, cancellationToken);
            all.Add(payhead);
            added++;
        }
        if (added > 0) await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayheadListDto>.Success(List(companyId, all, usage),
            added > 0 ? string.Format(PayheadMessages.DefaultsAddedFormat, added) : PayheadMessages.DefaultsAlreadyThere);
    }
}
