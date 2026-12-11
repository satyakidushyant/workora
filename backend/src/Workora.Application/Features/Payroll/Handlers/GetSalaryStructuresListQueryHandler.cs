using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetSalaryStructuresListQuery"/>.
/// </summary>
public class GetSalaryStructuresListQueryHandler : IRequestHandler<GetSalaryStructuresListQuery, ApiResponse<IReadOnlyList<SalaryStructureDto>>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IMapper _mapper;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSalaryStructuresListQueryHandler"/> class.
    /// </summary>
    public GetSalaryStructuresListQueryHandler(ISalaryStructureRepository salaryStructureRepository, IMapper mapper, ITenantContext tenantContext, IEntityIdResolver ids)
    {
        _ids = ids;
        _tenantContext = tenantContext;
        _salaryStructureRepository = salaryStructureRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<SalaryStructureDto>>> Handle(GetSalaryStructuresListQuery request, CancellationToken cancellationToken)
    {
        var structures = await _salaryStructureRepository.GetByCompanyIdAsync(await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1, cancellationToken);
        var dtos = await _mapper.Map<IReadOnlyList<SalaryStructureDto>>(structures).WithUuidsAsync(structures, _ids, cancellationToken);
        return ApiResponse<IReadOnlyList<SalaryStructureDto>>.Success(dtos);
    }
}
