using AutoMapper;
using MediatR;
using Workora.Application.Features.Designations.DTOs;
using Workora.Application.Features.Designations.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Handlers;

/// <summary>
/// Handler for <see cref="GetDesignationByIdQuery"/>.
/// </summary>
public class GetDesignationByIdQueryHandler : IRequestHandler<GetDesignationByIdQuery, ApiResponse<DesignationDto>>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDesignationByIdQueryHandler"/> class.
    /// </summary>
    public GetDesignationByIdQueryHandler(IDesignationRepository designationRepository, IMapper mapper)
    {
        _designationRepository = designationRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DesignationDto>> Handle(GetDesignationByIdQuery request, CancellationToken cancellationToken)
    {
        var designation = await _designationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (designation == null)
        {
            return ApiResponse<DesignationDto>.Fail(ResponseMessage.DesignationNotFound.GetDescription());
        }

        var dto = _mapper.Map<DesignationDto>(designation);
        return ApiResponse<DesignationDto>.Success(dto);
    }
}
