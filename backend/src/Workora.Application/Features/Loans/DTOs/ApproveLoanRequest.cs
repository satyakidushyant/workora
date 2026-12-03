using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Loans.DTOs;

/// <summary>Body of the approve endpoint.</summary>
public record ApproveLoanRequest(DateOnly DisbursementDate);
