using MediatR;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.Designations.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Handlers;

/// <summary>
/// Handler for <see cref="GetDesignationByIdQuery"/>.
/// </summary>
public class GetDesignationByIdQueryHandler : IRequestHandler<GetDesignationByIdQuery, ApiResponse<DesignationDto>>
{
    private readonly IDesignationRepository _designationRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDesignationByIdQueryHandler"/> class.
    /// </summary>
    public GetDesignationByIdQueryHandler(IDesignationRepository designationRepository)
    {
        _designationRepository = designationRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DesignationDto>> Handle(GetDesignationByIdQuery request, CancellationToken cancellationToken)
    {
        var designation = await _designationRepository.GetDetailAsync(request.Id, cancellationToken);
        if (designation == null)
        {
            return ApiResponse<DesignationDto>.Fail(DesignationMessages.NotFound);
        }

        return ApiResponse<DesignationDto>.Success(DesignationDto.From(designation));
    }
}
