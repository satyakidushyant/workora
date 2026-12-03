using AutoMapper;
using MediatR;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Handlers;

/// <summary>
/// Handler for <see cref="UpdateJobPostingCommand"/>.
/// </summary>
public class UpdateJobPostingCommandHandler : IRequestHandler<UpdateJobPostingCommand, ApiResponse<JobPostingDto>>
{
    private readonly IRecruitmentRepository _recruitmentRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateJobPostingCommandHandler"/> class.
    /// </summary>
    public UpdateJobPostingCommandHandler(
        IRecruitmentRepository recruitmentRepository,
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _recruitmentRepository = recruitmentRepository;
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<JobPostingDto>> Handle(UpdateJobPostingCommand request, CancellationToken cancellationToken)
    {
        var job = await _recruitmentRepository.GetJobWithDetailsAsync(request.Id, cancellationToken);
        if (job == null)
        {
            return ApiResponse<JobPostingDto>.Fail(RecruitmentMessages.JobPostingNotFound);
        }

        var department = await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken);
        if (department == null)
        {
            return ApiResponse<JobPostingDto>.Fail(DepartmentMessages.NotFound);
        }

        job.Update(
            request.DepartmentId,
            request.Title,
            request.Description,
            request.Requirements,
            request.EmploymentType,
            request.Location,
            request.ExperienceYearsMin,
            request.ExperienceYearsMax,
            request.SalaryMin,
            request.SalaryMax,
            request.ClosingDate);

        _recruitmentRepository.Update(job);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<JobPostingDto>(job);
        return ApiResponse<JobPostingDto>.Success(dto, RecruitmentMessages.JobPostingUpdated);
    }
}
