namespace Workora.Application.Features.Branches.DTOs;

/// <summary>
/// Data transfer object for creating a new branch.
/// </summary>
public record CreateBranchRequestDto(
    Guid CompanyId,
    string Name,
    string Code,
    string Location,
    string? Address,
    string Timezone,
    bool IsHeadOffice,
    string? State = null);
