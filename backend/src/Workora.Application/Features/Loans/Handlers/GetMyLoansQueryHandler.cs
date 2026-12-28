using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="GetMyLoansQuery"/>.</summary>
public class GetMyLoansQueryHandler : IRequestHandler<GetMyLoansQuery, ApiResponse<IReadOnlyList<LoanDto>>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetMyLoansQueryHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self, IEntityIdResolver ids)
    {
        _ids = ids;
        _loans = loans;
        _self = self;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LoanDto>>> Handle(GetMyLoansQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<LoanDto>>.Fail(error!);
        }

        var loans = await _loans.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<LoanDto>>.Success(await LoanDto.WithSchedulesAsync(loans, _ids, cancellationToken));
    }
}
