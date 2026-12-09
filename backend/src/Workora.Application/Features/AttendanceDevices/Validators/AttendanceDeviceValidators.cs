using FluentValidation;
using Workora.Application.Features.AttendanceDevices.Commands;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Application.Features.AttendanceDevices.Queries;
using L = Workora.Shared.Constants.Domain.AttendanceDeviceLimits;
using M = Workora.Shared.Constants.Messages.AttendanceDeviceMessages;

namespace Workora.Application.Features.AttendanceDevices.Validators;

/// <summary>Checks a new device.</summary>
public class RegisterAttendanceDeviceCommandValidator : AbstractValidator<RegisterAttendanceDeviceCommand>
{
    public RegisterAttendanceDeviceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(M.NameRequired)
            .MaximumLength(L.NameMaxLength).WithMessage(string.Format(M.NameTooLongFormat, L.NameMaxLength));
        RuleFor(x => x.SerialNumber).MaximumLength(L.SerialMaxLength).WithMessage(string.Format(M.SerialTooLongFormat, L.SerialMaxLength));
    }
}

/// <summary>Checks a device change.</summary>
public class UpdateAttendanceDeviceCommandValidator : AbstractValidator<UpdateAttendanceDeviceCommand>
{
    public UpdateAttendanceDeviceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(M.NameRequired)
            .MaximumLength(L.NameMaxLength).WithMessage(string.Format(M.NameTooLongFormat, L.NameMaxLength));
        RuleFor(x => x.SerialNumber).MaximumLength(L.SerialMaxLength).WithMessage(string.Format(M.SerialTooLongFormat, L.SerialMaxLength));
    }
}

/// <summary>Checks one punch.</summary>
public class DevicePunchDtoValidator : AbstractValidator<DevicePunchDto>
{
    public DevicePunchDtoValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().WithMessage(M.EmployeeCodeRequired)
            .MaximumLength(L.EmployeeCodeMaxLength).WithMessage(string.Format(M.EmployeeCodeTooLongFormat, L.EmployeeCodeMaxLength));
        RuleFor(x => x.PunchedAt).NotEqual(default(DateTimeOffset)).WithMessage(M.PunchTimeRequired);
    }
}

/// <summary>Checks an uploaded batch.</summary>
public class UploadPunchesCommandValidator : AbstractValidator<UploadPunchesCommand>
{
    public UploadPunchesCommandValidator()
    {
        RuleFor(x => x.Punches).NotEmpty().WithMessage(M.BatchEmpty)
            .Must(p => p == null || p.Count <= L.MaxPunchesPerBatch).WithMessage(string.Format(M.BatchTooLargeFormat, L.MaxPunchesPerBatch));
        RuleForEach(x => x.Punches).SetValidator(new DevicePunchDtoValidator());
    }
}

/// <summary>Checks a batch from a device.</summary>
public class ReceiveDevicePunchesCommandValidator : AbstractValidator<ReceiveDevicePunchesCommand>
{
    public ReceiveDevicePunchesCommandValidator()
    {
        RuleFor(x => x.Punches).NotEmpty().WithMessage(M.BatchEmpty)
            .Must(p => p == null || p.Count <= L.MaxPunchesPerBatch).WithMessage(string.Format(M.BatchTooLargeFormat, L.MaxPunchesPerBatch));
        RuleForEach(x => x.Punches).SetValidator(new DevicePunchDtoValidator());
    }
}

/// <summary>Checks a punch log page.</summary>
public class GetAttendancePunchesQueryValidator : AbstractValidator<GetAttendancePunchesQuery>
{
    public GetAttendancePunchesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, L.MaxPageSize).WithMessage(string.Format(M.PageSizeFormat, L.MaxPageSize));
    }
}
