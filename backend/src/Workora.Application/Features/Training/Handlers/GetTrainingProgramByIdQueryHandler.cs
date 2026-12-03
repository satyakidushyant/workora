using AutoMapper;
using MediatR;
using Workora.Application.Features.Training.DTOs;
using Workora.Application.Features.Training.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Handlers;

/// <summary>
/// Handler for <see cref="GetTrainingProgramByIdQuery"/>.
/// </summary>
public class GetTrainingProgramByIdQueryHandler : IRequestHandler<GetTrainingProgramByIdQuery, ApiResponse<TrainingProgramDto>>
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetTrainingProgramByIdQueryHandler"/> class.
    /// </summary>
    public GetTrainingProgramByIdQueryHandler(ITrainingRepository trainingRepository, IMapper mapper)
    {
        _trainingRepository = trainingRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDto>> Handle(GetTrainingProgramByIdQuery request, CancellationToken cancellationToken)
    {
        var program = await _trainingRepository.GetWithEnrollmentsAsync(request.Id, cancellationToken);
        if (program == null)
        {
            return ApiResponse<TrainingProgramDto>.Fail(ResponseMessage.TrainingProgramNotFound.GetDescription());
        }

        var dto = _mapper.Map<TrainingProgramDto>(program);
        return ApiResponse<TrainingProgramDto>.Success(dto);
    }
}
