using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands.ApprovePayrollRun;

/// <summary>
/// Handler for <see cref="ApprovePayrollRunCommand"/>.
/// </summary>
public class ApprovePayrollRunCommandHandler : IRequestHandler<ApprovePayrollRunCommand, ApiResponse<PayrollRunDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApprovePayrollRunCommandHandler"/> class.
    /// </summary>
    public ApprovePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _payrollRepository = payrollRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(ApprovePayrollRunCommand request, CancellationToken ct)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(request.Id, ct);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(ResponseMessage.PayrollRunNotFound.GetDescription());
        }

        if (run.Status != PayrollStatus.Calculated)
        {
            return ApiResponse<PayrollRunDto>.Fail(ResponseMessage.PayrollRunMustBeCalculatedToApprove.GetDescription());
        }

        if (run.Payslips.Count == 0)
        {
            return ApiResponse<PayrollRunDto>.Fail("This payroll has no payslips. Assign salaries and calculate it again.");
        }

        var approverUserId = 0;
        if (_currentUserService.UserId.HasValue)
        {
            var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, ct);
            if (user != null) approverUserId = user.Id;
        }

        run.Approve(approverUserId);
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(ct);

        var dto = _mapper.Map<PayrollRunDto>(run);
        return ApiResponse<PayrollRunDto>.Success(dto, ResponseMessage.PayrollRunApproved.GetDescription());
    }
}
