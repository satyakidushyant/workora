using MediatR;
using Workora.Application.Features.Users.DTOs;
using Workora.Application.Features.Users.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handler for <see cref="GetUserCompanyAccessQuery"/>.
/// </summary>
public class GetUserCompanyAccessQueryHandler : IRequestHandler<GetUserCompanyAccessQuery, ApiResponse<List<UserCompanyAccessDto>>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserCompanyAccessRepository _accessRepository;
    private readonly IGenericRepository<Company> _companyRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetUserCompanyAccessQueryHandler"/> class.
    /// </summary>
    public GetUserCompanyAccessQueryHandler(
        IUserRepository userRepository,
        IUserCompanyAccessRepository accessRepository,
        IGenericRepository<Company> companyRepository)
    {
        _userRepository = userRepository;
        _accessRepository = accessRepository;
        _companyRepository = companyRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<List<UserCompanyAccessDto>>> Handle(GetUserCompanyAccessQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user == null)
        {
            return ApiResponse<List<UserCompanyAccessDto>>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        var grants = await _accessRepository.GetByUserAsync(user.Id, cancellationToken);
        var companyIds = grants.Select(g => g.CompanyId).ToList();
        var companies = _companyRepository.GetQueryable()
            .Where(c => companyIds.Contains(c.Id))
            .ToDictionary(c => c.Id);

        var result = grants
            .Where(g => companies.ContainsKey(g.CompanyId))
            .Select(g => new UserCompanyAccessDto(companies[g.CompanyId].Uuid, companies[g.CompanyId].Code, companies[g.CompanyId].Name, g.IsDefault))
            .ToList();

        return ApiResponse<List<UserCompanyAccessDto>>.Success(result);
    }
}
