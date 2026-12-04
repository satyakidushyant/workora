namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>What an import added and what it left out, and why.</summary>
public record HolidayImportResultDto(int Added, IReadOnlyList<HolidaySkipDto> Skipped);

/// <summary>A holiday an import left out.</summary>
public record HolidaySkipDto(DateOnly Date, string Name, string Reason);
