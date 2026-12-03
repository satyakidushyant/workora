using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Shared.Responses;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;

using Workora.Shared.Constants;

namespace Workora.Application.Features.SuperAdmin.Commands.CreateSubscriptionPlan;

/// <summary>
/// Handler for <see cref="CreateSubscriptionPlanCommand"/>.
/// </summary>
public class CreateSubscriptionPlanCommandHandler : IRequestHandler<CreateSubscriptionPlanCommand, ApiResponse<SubscriptionPlanDto>>
{
    private readonly IGenericRepository<SubscriptionPlan> _planRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateSubscriptionPlanCommandHandler"/> class.
    /// </summary>
    public CreateSubscriptionPlanCommandHandler(
        IGenericRepository<SubscriptionPlan> planRepository,
        IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executes the creation of a subscription plan.
    /// </summary>
    public async Task<ApiResponse<SubscriptionPlanDto>> Handle(CreateSubscriptionPlanCommand request, CancellationToken cancellationToken)
    {
        var code = string.IsNullOrWhiteSpace(request.Code) ? request.Name : request.Code;
        var plan = SubscriptionPlan.Create(
            request.Name,
            request.Description,
            request.Price,
            request.MaxEmployees,
            request.BillingCycle,
            code,
            request.MaxCompanies,
            request.TrialDays);
        plan.UpdateLimits(request.MaxCompanies, request.TrialDays, request.IsPublic);

        if (await _planRepository.GetFirstOrDefaultAsync(p => p.Code == plan.Code, cancellationToken) != null)
        {
            return ApiResponse<SubscriptionPlanDto>.Fail($"A plan with code {plan.Code} already exists.");
        }

        plan.SetModules(ModuleCodes.Core.Concat(request.Modules ?? new List<string>()));

        await _planRepository.AddAsync(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = SubscriptionPlanDto.From(plan);

        return ApiResponse<SubscriptionPlanDto>.Success(dto, ResponseMessage.SubscriptionPlanCreated.GetDescription());
    }
}
