using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Shifts.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Handler for <see cref="GetShiftByIdQuery"/>.
/// </summary>
public class GetShiftByIdQueryHandler : IRequestHandler<GetShiftByIdQuery, ApiResponse<ShiftDto>>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetShiftByIdQueryHandler"/> class.
    /// </summary>
    public GetShiftByIdQueryHandler(IShiftRepository shiftRepository, IEntityIdResolver ids)
    {
        _shiftRepository = shiftRepository;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftDto>> Handle(GetShiftByIdQuery request, CancellationToken cancellationToken)
    {
        var shift = await _shiftRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (shift == null)
        {
            return ApiResponse<ShiftDto>.Fail(ShiftMessages.NotFound);
        }

        var dto = (await ShiftDto.FromAsync([shift], _ids, cancellationToken))[0];
        return ApiResponse<ShiftDto>.Success(dto);
    }
}
