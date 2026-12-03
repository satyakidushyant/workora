using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for <see cref="UserCompanyAccess"/>.
/// </summary>
public class UserCompanyAccessConfiguration : IEntityTypeConfiguration<UserCompanyAccess>
{
    public void Configure(EntityTypeBuilder<UserCompanyAccess> builder)
    {
        builder.ToTable("user_company_access");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.Uuid).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.CompanyId }).IsUnique();

        // At most one default company per user.
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("is_default")
            .HasDatabaseName("ix_user_company_access_user_id_default");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
