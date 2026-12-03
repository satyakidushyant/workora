using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands.SetStatutoryIds;

/// <summary>
/// Sets an employee's PAN, UAN and ESIC number. Blank values clear them.
/// </summary>
public record SetStatutoryIdsCommand(int EmployeeId, string? Pan, string? Uan, string? EsicNumber) : IRequest<ApiResponse<bool>>
{
    /// <summary>Trims and upper-cases a value; blank becomes null.</summary>
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : Regex.Replace(value, "\\s+", string.Empty).ToUpperInvariant();
}

/// <summary>
/// Validates <see cref="SetStatutoryIdsCommand"/>.
/// </summary>
public class SetStatutoryIdsCommandValidator : AbstractValidator<SetStatutoryIdsCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public SetStatutoryIdsCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0);
        RuleFor(x => x.Pan)
            .Must(v => Matches(v, "^[A-Z]{5}[0-9]{4}[A-Z]$"))
            .WithMessage("PAN is 10 characters, like ABCDE1234F.");
        RuleFor(x => x.Uan)
            .Must(v => Matches(v, "^[0-9]{12}$"))
            .WithMessage("UAN is 12 digits.");
        RuleFor(x => x.EsicNumber)
            .Must(v => Matches(v, "^([0-9]{10}|[0-9]{17})$"))
            .WithMessage("ESIC number is 10 digits (or the 17-digit insurance number).");
    }

    private static bool Matches(string? value, string pattern)
    {
        var normalized = SetStatutoryIdsCommand.Normalize(value);
        return normalized == null || Regex.IsMatch(normalized, pattern);
    }
}

/// <summary>
/// Handler for <see cref="SetStatutoryIdsCommand"/>.
/// </summary>
public class SetStatutoryIdsCommandHandler : IRequestHandler<SetStatutoryIdsCommand, ApiResponse<bool>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public SetStatutoryIdsCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SetStatutoryIdsCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        var pan = SetStatutoryIdsCommand.Normalize(request.Pan);
        var uan = SetStatutoryIdsCommand.Normalize(request.Uan);
        var esic = SetStatutoryIdsCommand.Normalize(request.EsicNumber);

        var clashes = await _employeeRepository.GetStatutoryIdClashesAsync(employee.Id, pan, uan, esic, cancellationToken);
        var errors = new List<FieldError>();
        if (clashes.Pan) errors.Add(new FieldError("pan", ResponseMessage.PanAlreadyUsed.GetDescription()));
        if (clashes.Uan) errors.Add(new FieldError("uan", ResponseMessage.UanAlreadyUsed.GetDescription()));
        if (clashes.EsicNumber) errors.Add(new FieldError("esicNumber", ResponseMessage.EsicNumberAlreadyUsed.GetDescription()));
        if (errors.Count > 0)
        {
            return ApiResponse<bool>.Fail(errors[0].Message, errors);
        }

        employee.SetStatutoryIds(pan, uan, esic);
        _employeeRepository.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ResponseMessage.StatutoryIdsUpdated.GetDescription());
    }
}
