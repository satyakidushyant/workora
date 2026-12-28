using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetSalaryStructureByIdQuery"/>.
/// </summary>
public class GetSalaryStructureByIdQueryHandler : IRequestHandler<GetSalaryStructureByIdQuery, ApiResponse<SalaryStructureDto>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSalaryStructureByIdQueryHandler"/> class.
    /// </summary>
    public GetSalaryStructureByIdQueryHandler(ISalaryStructureRepository salaryStructureRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _salaryStructureRepository = salaryStructureRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryStructureDto>> Handle(GetSalaryStructureByIdQuery request, CancellationToken cancellationToken)
    {
        var structure = await _salaryStructureRepository.GetWithComponentsAsync(await _ids.IdOrNoMatchAsync<SalaryStructure>(request.Id, cancellationToken), cancellationToken);
        if (structure == null)
        {
            return ApiResponse<SalaryStructureDto>.Fail(PayrollMessages.SalaryStructureNotFound);
        }

        var dto = await _mapper.Map<SalaryStructureDto>(structure).WithUuidsAsync(structure, _ids, cancellationToken);
        return ApiResponse<SalaryStructureDto>.Success(dto);
    }
}
