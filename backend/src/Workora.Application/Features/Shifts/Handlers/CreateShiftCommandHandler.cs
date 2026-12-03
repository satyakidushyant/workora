using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="CreateShiftCommand"/>.
/// </summary>
public class CreateShiftCommandHandler : IRequestHandler<CreateShiftCommand, ApiResponse<ShiftDto>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateShiftCommandHandler"/> class.
    /// </summary>
    public CreateShiftCommandHandler(
        IShiftRepository shiftRepository,
        ICompanyRepository companyRepository,
        IBranchRepository branchRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _shiftRepository = shiftRepository;
        _companyRepository = companyRepository;
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftDto>> Handle(CreateShiftCommand request, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByIdAsync(request.CompanyId, cancellationToken);
        if (company == null)
        {
            return ApiResponse<ShiftDto>.Fail(ResponseMessage.CompanyNotFound.GetDescription());
        }

        if (request.BranchId.HasValue)
        {
            var branch = await _branchRepository.GetByIdAsync(request.BranchId.Value, cancellationToken);
            if (branch == null || branch.CompanyId != request.CompanyId)
            {
                return ApiResponse<ShiftDto>.Fail("Choose a branch of this company.");
            }
        }

        var isUnique = await _shiftRepository.IsCodeUniqueAsync(request.CompanyId, request.Code, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<ShiftDto>.Fail(ResponseMessage.ShiftCodeAlreadyExists.GetDescription());
        }

        var shift = Shift.Create(
            request.CompanyId,
            request.Name,
            request.Code,
            request.StartTime,
            request.EndTime,
            request.SpansMidnight,
            request.GracePeriodMinutes,
            request.BreakMinutes,
            request.BranchId,
            request.Description);

        await _shiftRepository.AddAsync(shift, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<ShiftDto>(shift);
        return ApiResponse<ShiftDto>.Success(dto, ResponseMessage.ShiftCreated.GetDescription());
    }
}
