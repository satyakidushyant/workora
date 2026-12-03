using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Designations.Commands;
using Workora.Application.Features.Designations.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Designations.Handlers;

/// <summary>
/// Handler for <see cref="CreateDesignationCommand"/>.
/// </summary>
public class CreateDesignationCommandHandler : IRequestHandler<CreateDesignationCommand, ApiResponse<DesignationDto>>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateDesignationCommandHandler"/> class.
    /// </summary>
    public CreateDesignationCommandHandler(
        IDesignationRepository designationRepository,
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _designationRepository = designationRepository;
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DesignationDto>> Handle(CreateDesignationCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken);
        if (department == null)
        {
            return ApiResponse<DesignationDto>.Fail(ResponseMessage.DepartmentNotFound.GetDescription());
        }

        var isUnique = await _designationRepository.IsTitleUniqueAsync(request.DepartmentId, request.Title, null, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<DesignationDto>.Fail(ResponseMessage.DesignationTitleAlreadyExists.GetDescription());
        }

        var designation = Designation.Create(
            request.DepartmentId,
            request.Title,
            request.Level,
            request.Grade,
            request.Description);

        await _designationRepository.AddAsync(designation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<DesignationDto>(designation);
        return ApiResponse<DesignationDto>.Success(dto, ResponseMessage.DesignationCreated.GetDescription());
    }
}
