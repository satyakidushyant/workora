using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="GetLoanByIdQuery"/>.</summary>
public class GetLoanByIdQueryHandler : IRequestHandler<GetLoanByIdQuery, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetLoanByIdQueryHandler(ILoanRepository loans) => _loans = loans;

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
    {
        var loan = await _loans.GetWithSchedulesAsync(request.Id, cancellationToken);
        return loan == null
            ? ApiResponse<LoanDto>.Fail(ResponseMessage.LoanNotFound.GetDescription())
            : ApiResponse<LoanDto>.Success(LoanDto.From(loan, true));
    }
}
