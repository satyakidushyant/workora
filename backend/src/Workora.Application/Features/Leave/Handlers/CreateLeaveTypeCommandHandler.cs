using AutoMapper;
using MediatR;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="CreateLeaveTypeCommand"/>.
/// </summary>
public class CreateLeaveTypeCommandHandler : IRequestHandler<CreateLeaveTypeCommand, ApiResponse<LeaveTypeDto>>
{
    private const string CodeTaken = "Another leave type already uses this code.";
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateLeaveTypeCommandHandler"/> class.
    /// </summary>
    public CreateLeaveTypeCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ICompanyRepository companyRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveTypeDto>> Handle(CreateLeaveTypeCommand request, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByUuidAsync(request.CompanyId, cancellationToken);
        if (company == null)
        {
            return ApiResponse<LeaveTypeDto>.Fail(CompanyMessages.NotFound);
        }

        if (await _leaveRequestRepository.IsLeaveTypeCodeTakenAsync(company.Id, request.Code, null, cancellationToken))
        {
            return ApiResponse<LeaveTypeDto>.Fail(CodeTaken, [new FieldError("Code", CodeTaken)]);
        }

        var leaveType = LeaveType.Create(
            company.Id,
            request.Name.Trim(),
            request.Code.Trim(),
            request.AnnualQuota,
            request.RequiresHrApproval,
            request.AllowNegativeBalance,
            request.Description,
            request.IsPaid);
        leaveType.SetAccrualPolicy(request.AccrualMethod, request.CarryForwardLimit);
        leaveType.SetEncashmentPolicy(request.IsEncashable, request.EncashMaxDaysPerYear, request.EncashMinBalance);

        await _leaveRequestRepository.AddLeaveTypeAsync(leaveType, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<LeaveTypeDto>(leaveType);
        dto.CompanyId = company.Uuid;
        return ApiResponse<LeaveTypeDto>.Success(dto, LeaveMessages.TypeCreated);
    }
}
