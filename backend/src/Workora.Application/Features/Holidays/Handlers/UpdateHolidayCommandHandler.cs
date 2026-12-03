using AutoMapper;
using MediatR;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Handlers;

/// <summary>
/// Handler for <see cref="UpdateHolidayCommand"/>.
/// </summary>
public class UpdateHolidayCommandHandler : IRequestHandler<UpdateHolidayCommand, ApiResponse<HolidayDto>>
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateHolidayCommandHandler"/> class.
    /// </summary>
    public UpdateHolidayCommandHandler(
        IHolidayRepository holidayRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _holidayRepository = holidayRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HolidayDto>> Handle(UpdateHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = await _holidayRepository.GetByIdAsync(request.Id, cancellationToken);
        if (holiday == null)
        {
            return ApiResponse<HolidayDto>.Fail(HolidayMessages.NotFound);
        }

        var isUnique = await _holidayRepository.IsDateUniqueAsync(holiday.CompanyId, request.Date, request.BranchId, request.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<HolidayDto>.Fail(HolidayMessages.AlreadyExists);
        }

        holiday.Update(request.Name, request.Date, request.Type, request.BranchId, request.Description);
        _holidayRepository.Update(holiday);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<HolidayDto>(holiday);
        return ApiResponse<HolidayDto>.Success(dto, HolidayMessages.Updated);
    }
}
