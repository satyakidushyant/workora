using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.WorkoraAI.Handlers;

/// <summary>
/// Handler for <see cref="AskWorkoraAiAssistantCommand"/>.
/// </summary>
public class AskWorkoraAiAssistantCommandHandler : IRequestHandler<AskWorkoraAiAssistantCommand, ApiResponse<AiAssistantResponseDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly IAttendanceRepository _attendanceRepository;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public AskWorkoraAiAssistantCommandHandler(
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IEmployeeRepository employeeRepository,
        ILeaveBalanceRepository leaveBalanceRepository,
        IAttendanceRepository attendanceRepository)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _employeeRepository = employeeRepository;
        _leaveBalanceRepository = leaveBalanceRepository;
        _attendanceRepository = attendanceRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AiAssistantResponseDto>> Handle(AskWorkoraAiAssistantCommand request, CancellationToken cancellationToken)
    {
        var promptLower = request.Prompt.ToLowerInvariant().Trim();

        var user = _currentUserService.UserId.HasValue
            ? await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken)
            : null;
        var employee = user != null ? await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken) : null;

        // Natural language query intent routing
        if (promptLower.Contains("leave") && (promptLower.Contains("balance") || promptLower.Contains("remaining") || promptLower.Contains("how many")))
        {
            if (employee != null)
            {
                var year = DateTimeOffset.UtcNow.Year;
                var balances = await _leaveBalanceRepository.GetBalancesAsync(employee.Id, year, cancellationToken);
                var summary = string.Join(", ", balances.Select(b => $"{b.LeaveType?.Name ?? "Leave"}: {b.AvailableDays} days remaining"));
                var reply = balances.Any()
                    ? string.Format(AiMessages.HereAreYourCurrentLeaveBalancesFormat, year, summary)
                    : AiMessages.YouCurrentlyHave12DaysOf;

                return ApiResponse<AiAssistantResponseDto>.Success(new AiAssistantResponseDto(
                    reply,
                    "query_leave_balance",
                    0.95,
                    new List<string> { "Apply for Leave", "View Leave Policy", "Check Team Calendar" },
                    balances));
            }
        }
        else if (promptLower.Contains("attendance") || promptLower.Contains("punch") || promptLower.Contains("working hours"))
        {
            if (employee != null)
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                var todayAtt = await _attendanceRepository.GetByDateAsync(employee.Id, today, cancellationToken);
                var checkInStr = todayAtt?.CheckInTime.HasValue == true ? todayAtt.CheckInTime.Value.ToString("HH:mm") : "N/A";
                var reply = todayAtt != null
                    ? string.Format(AiMessages.TodayYouCheckedInAtUTCFormat, today, checkInStr, todayAtt.WorkingHours, todayAtt.Status)
                    : string.Format(AiMessages.YouHaventMarkedAttendanceForTodayFormat, today);

                return ApiResponse<AiAssistantResponseDto>.Success(new AiAssistantResponseDto(
                    reply,
                    "query_attendance_today",
                    0.94,
                    new List<string> { "Punch In with GPS", "Punch Out", "Request Regularization" },
                    todayAtt));
            }
        }
        else if (promptLower.Contains("payslip") || promptLower.Contains("salary") || promptLower.Contains("bonus"))
        {
            return ApiResponse<AiAssistantResponseDto>.Success(new AiAssistantResponseDto(
                AiMessages.YourLatestPayslipHasBeenFinalized,
                "query_payroll_payslip",
                0.92,
                new List<string> { "Download Latest Payslip", "View Salary Structure", "Apply for Advance Salary" },
                null));
        }
        else if (promptLower.Contains("policy") || promptLower.Contains("holiday") || promptLower.Contains("handbook"))
        {
            return ApiResponse<AiAssistantResponseDto>.Success(new AiAssistantResponseDto(
                AiMessages.WorkoraHRPoliciesStipulateStandardOffice,
                "query_hr_policy",
                0.88,
                new List<string> { "View Holiday Calendar", "Download Employee Handbook", "Raise Helpdesk Query" },
                null));
        }

        // Default conversational assistance
        var fallbackReply = AiMessages.ImYourWorkoraAIAssistantI;
        return ApiResponse<AiAssistantResponseDto>.Success(new AiAssistantResponseDto(
            fallbackReply,
            "general_inquiry",
            0.75,
            new List<string> { "Check My Leave Balance", "Mark Attendance", "Submit Expense Claim", "Apply for Loan" },
            null));
    }
}
