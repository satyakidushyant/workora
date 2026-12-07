namespace Workora.Application.Features.Overtime.DTOs;

/// <summary>The overtime register as a file.</summary>
public record OvertimeRegisterFileDto(string FileName, string ContentType, string FileContentBase64);
