using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="UpdateSalaryStructureCommand"/>.
/// </summary>
public class UpdateSalaryStructureCommandHandler : IRequestHandler<UpdateSalaryStructureCommand, ApiResponse<SalaryStructureDto>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateSalaryStructureCommandHandler"/> class.
    /// </summary>
    public UpdateSalaryStructureCommandHandler(
        ISalaryStructureRepository salaryStructureRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _salaryStructureRepository = salaryStructureRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryStructureDto>> Handle(UpdateSalaryStructureCommand request, CancellationToken cancellationToken)
    {
        var structure = await _salaryStructureRepository.GetWithComponentsAsync(await _ids.IdOrNoMatchAsync<SalaryStructure>(request.Id, cancellationToken), cancellationToken);
        if (structure == null)
        {
            return ApiResponse<SalaryStructureDto>.Fail(PayrollMessages.SalaryStructureNotFound);
        }

        if (await _salaryStructureRepository.IsNameTakenAsync(structure.CompanyId, request.Name, structure.Id, cancellationToken))
        {
            const string taken = "Another salary structure already uses this name.";
            return ApiResponse<SalaryStructureDto>.Fail(taken, [new FieldError("Name", taken)]);
        }

        structure.Update(request.Name.Trim(), string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim());

        var newComponents = request.Components.Select(comp => SalaryComponent.Create(
            structure.Id,
            comp.Name.Trim(),
            comp.Code.Trim(),
            comp.Type,
            comp.CalculationType,
            comp.DefaultValue,
            comp.IsTaxable,
            comp.Formula,
            comp.IsPfWage ?? false,
            comp.IsEsiWage ?? true
        )).ToList();

        structure.SetComponents(newComponents);

        _salaryStructureRepository.Update(structure);
        _unitOfWork.ExpectVersion(structure, request.Version);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await _mapper.Map<SalaryStructureDto>(structure).WithUuidsAsync(structure, _ids, cancellationToken);
        return ApiResponse<SalaryStructureDto>.Success(dto, PayrollMessages.SalaryStructureUpdated);
    }
}
