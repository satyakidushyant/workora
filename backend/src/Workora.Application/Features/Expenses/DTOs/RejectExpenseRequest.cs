using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Expenses.DTOs;

/// <summary>Body of the reject endpoint.</summary>
public record RejectExpenseRequest(string Reason);
