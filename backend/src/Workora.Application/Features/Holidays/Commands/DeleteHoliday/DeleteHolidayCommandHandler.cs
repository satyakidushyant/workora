using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Holidays.DTOs;
namespace Workora.Application.Features.Holidays.Commands.DeleteHoliday;

/// <summary>
/// Handler for <see cref="DeleteHolidayCommand"/>.
/// </summary>
public class DeleteHolidayCommandHandler : IRequestHandler<DeleteHolidayCommand, ApiResponse<bool>>
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteHolidayCommandHandler"/> class.
    /// </summary>
    public DeleteHolidayCommandHandler(IHolidayRepository holidayRepository, IUnitOfWork unitOfWork)
    {
        _holidayRepository = holidayRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = await _holidayRepository.GetByIdAsync(request.Id, cancellationToken);
        if (holiday == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.HolidayNotFound.GetDescription());
        }

        _holidayRepository.Remove(holiday);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.HolidayDeleted.GetDescription());
    }
}
