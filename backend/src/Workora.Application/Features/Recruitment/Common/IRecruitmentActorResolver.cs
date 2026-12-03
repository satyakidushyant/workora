namespace Workora.Application.Features.Recruitment.Common;

/// <summary>Works out the signed-in <see cref="RecruitmentActor"/>.</summary>
public interface IRecruitmentActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<RecruitmentActor> ResolveAsync(CancellationToken cancellationToken);
}
