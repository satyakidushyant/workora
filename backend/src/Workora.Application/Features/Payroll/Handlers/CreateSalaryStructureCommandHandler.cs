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
/// Handler for <see cref="CreateSalaryStructureCommand"/>.
/// </summary>
public class CreateSalaryStructureCommandHandler : IRequestHandler<CreateSalaryStructureCommand, ApiResponse<SalaryStructureDto>>
{
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateSalaryStructureCommandHandler"/> class.
    /// </summary>
    public CreateSalaryStructureCommandHandler(
        ISalaryStructureRepository salaryStructureRepository,
        ICompanyRepository companyRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _salaryStructureRepository = salaryStructureRepository;
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryStructureDto>> Handle(CreateSalaryStructureCommand request, CancellationToken cancellationToken)
    {
        var company = await _companyRepository.GetByUuidAsync(request.CompanyId, cancellationToken);
        if (company == null)
        {
            return ApiResponse<SalaryStructureDto>.Fail(CompanyMessages.NotFound);
        }

        if (await _salaryStructureRepository.IsNameTakenAsync(company.Id, request.Name, null, cancellationToken))
        {
            const string taken = "Another salary structure already uses this name.";
            return ApiResponse<SalaryStructureDto>.Fail(taken, [new FieldError("Name", taken)]);
        }

        var structure = SalaryStructure.Create(company.Id, request.Name.Trim(), string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim());

        foreach (var comp in request.Components)
        {
            var componentEntity = SalaryComponent.Create(
                0,
                comp.Name.Trim(),
                comp.Code.Trim(),
                comp.Type,
                comp.CalculationType,
                comp.DefaultValue,
                comp.IsTaxable,
                comp.Formula,
                comp.IsPfWage ?? false,
                comp.IsEsiWage ?? true);

            structure.AddComponent(componentEntity);
        }

        await _salaryStructureRepository.AddAsync(structure, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var loaded = await _salaryStructureRepository.GetWithComponentsAsync(structure.Id, cancellationToken);
        var dto = await _mapper.Map<SalaryStructureDto>(loaded ?? structure).WithUuidsAsync(loaded ?? structure, _ids, cancellationToken);
        return ApiResponse<SalaryStructureDto>.Success(dto, PayrollMessages.SalaryStructureCreated);
    }
}
