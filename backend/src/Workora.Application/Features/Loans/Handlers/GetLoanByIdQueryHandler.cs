using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="GetLoanByIdQuery"/>.</summary>
public class GetLoanByIdQueryHandler : IRequestHandler<GetLoanByIdQuery, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetLoanByIdQueryHandler(ILoanRepository loans, IEntityIdResolver ids)
    {
        _ids = ids;
        _loans = loans;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
    {
        var loan = await _loans.GetWithSchedulesAsync(await _ids.IdOrNoMatchAsync<LoanRecord>(request.Id, cancellationToken), cancellationToken);
        return loan == null
            ? ApiResponse<LoanDto>.Fail(LoanMessages.NotFound)
            : ApiResponse<LoanDto>.Success(await LoanDto.WithScheduleAsync(loan, _ids, cancellationToken));
    }
}
