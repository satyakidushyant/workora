namespace Workora.Application.Features.Users.CompanyAccess;

/// <summary>
/// One company a user may work in.
/// </summary>
/// <param name="CompanyUuid">The company uuid.</param>
/// <param name="Code">The company code.</param>
/// <param name="Name">The company name.</param>
/// <param name="IsDefault">Whether the user starts in this company after sign-in.</param>
public record UserCompanyAccessDto(Guid CompanyUuid, string Code, string Name, bool IsDefault);
