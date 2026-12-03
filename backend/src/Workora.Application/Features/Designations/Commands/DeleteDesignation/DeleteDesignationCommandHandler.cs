using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Designations.DTOs;
namespace Workora.Application.Features.Designations.Commands.DeleteDesignation;

/// <summary>
/// Handler for <see cref="DeleteDesignationCommand"/>.
/// </summary>
public class DeleteDesignationCommandHandler : IRequestHandler<DeleteDesignationCommand, ApiResponse<bool>>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteDesignationCommandHandler"/> class.
    /// </summary>
    public DeleteDesignationCommandHandler(IDesignationRepository designationRepository, IUnitOfWork unitOfWork)
    {
        _designationRepository = designationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteDesignationCommand request, CancellationToken cancellationToken)
    {
        var designation = await _designationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (designation == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.DesignationNotFound.GetDescription());
        }

        _designationRepository.Remove(designation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.DesignationDeleted.GetDescription());
    }
}
