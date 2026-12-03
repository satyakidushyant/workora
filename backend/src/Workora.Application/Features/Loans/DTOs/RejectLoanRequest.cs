using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Loans.DTOs;

/// <summary>Body of the reject endpoint.</summary>
public record RejectLoanRequest(string Reason);
