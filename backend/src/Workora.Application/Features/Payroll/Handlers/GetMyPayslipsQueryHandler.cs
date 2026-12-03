using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetMyPayslipsQuery"/>.
/// </summary>
public class GetMyPayslipsQueryHandler : IRequestHandler<GetMyPayslipsQuery, ApiResponse<IReadOnlyList<PayslipDto>>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyPayslipsQueryHandler"/> class.
    /// </summary>
    public GetMyPayslipsQueryHandler(
        IPayrollRepository payrollRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IMapper mapper)
    {
        _payrollRepository = payrollRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<PayslipDto>>> Handle(GetMyPayslipsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId == null)
        {
            return ApiResponse<IReadOnlyList<PayslipDto>>.Fail(ResponseMessage.UserContextUnavailable.GetDescription());
        }

        var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
        if (user == null)
        {
            return ApiResponse<IReadOnlyList<PayslipDto>>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        var employee = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<PayslipDto>>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        var payslips = await _payrollRepository.GetEmployeePayslipsAsync(employee.Id, request.Year, cancellationToken);
        // Employees see a payslip once its payroll is approved.
        var released = payslips
            .Where(p => p.PayrollRun.Status is PayrollStatus.Approved or PayrollStatus.Disbursed)
            .ToList();
        var dtos = _mapper.Map<IReadOnlyList<PayslipDto>>(released);
        return ApiResponse<IReadOnlyList<PayslipDto>>.Success(dtos);
    }
}
