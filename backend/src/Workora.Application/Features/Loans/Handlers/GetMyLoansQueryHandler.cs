using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Queries;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="GetMyLoansQuery"/>.</summary>
public class GetMyLoansQueryHandler : IRequestHandler<GetMyLoansQuery, ApiResponse<IReadOnlyList<LoanDto>>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetMyLoansQueryHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self)
    {
        _loans = loans;
        _self = self;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LoanDto>>> Handle(GetMyLoansQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<LoanDto>>.Fail(error!.Value.GetDescription());
        }

        var loans = await _loans.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<LoanDto>>.Success(loans.Select(l => LoanDto.From(l, true)).ToList());
    }
}
