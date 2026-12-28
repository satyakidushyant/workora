using System.Text.Json;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Workora.Domain.Common;
using Workora.Domain.Entities;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Persistence;

/// <summary>
/// Tenancy conventions for <see cref="AppDbContext"/>: named global query filters and tenant indexes.
/// See MultiTenancy_Architecture.md §5.2.
/// </summary>
public partial class AppDbContext
{
    private static readonly MethodInfo ApplyFiltersMethod = typeof(AppDbContext)
        .GetMethod(nameof(ApplyFilters), BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // EmailAddress is a value object stored as text. Declaring it here keeps EF from ever
        // discovering it as an entity type while the model is built.
        configurationBuilder.Properties<EmailAddress>().HaveConversion<EmailAddressConverter>();
        configurationBuilder.Properties<OfferLetterTerms>().HaveConversion<OfferLetterTermsConverter>().HaveColumnType("jsonb");
        base.ConfigureConventions(configurationBuilder);
    }

    private sealed class OfferLetterTermsConverter : ValueConverter<OfferLetterTerms, string>
    {
        public OfferLetterTermsConverter()
            : base(v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null), v => JsonSerializer.Deserialize<OfferLetterTerms>(v, (JsonSerializerOptions?)null)!)
        {
        }
    }

    private sealed class EmailAddressConverter : ValueConverter<EmailAddress, string>
    {
        public EmailAddressConverter()
            : base(v => v.Value, v => EmailAddress.Create(v))
        {
        }
    }

    /// <summary>
    /// Applies the SoftDelete, Tenant and Company named query filters to every root entity type
    /// according to the marker interfaces it implements, and indexes every tenant column.
    /// </summary>
    private void ApplyTenancyConventions(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (entityType.IsOwned() || entityType.BaseType != null)
            {
                continue;
            }

            var clrType = entityType.ClrType;
            ApplyFiltersMethod.MakeGenericMethod(clrType).Invoke(this, new object[] { modelBuilder });

            if (typeof(ITenantEntity).IsAssignableFrom(clrType) || typeof(ITenantOptional).IsAssignableFrom(clrType))
            {
                modelBuilder.Entity(clrType).HasIndex(nameof(ITenantEntity.TenantId));
            }
        }
    }

    private void ApplyFilters<TEntity>(ModelBuilder modelBuilder) where TEntity : class
    {
        var builder = modelBuilder.Entity<TEntity>();
        var type = typeof(TEntity);

        if (typeof(ISoftDeletable).IsAssignableFrom(type))
        {
            builder.HasQueryFilter(QueryFilters.SoftDelete, BuildSoftDeleteFilter<TEntity>());
        }

        if (typeof(ITenantEntity).IsAssignableFrom(type))
        {
            builder.HasQueryFilter(QueryFilters.Tenant, Cast<ITenantEntity, TEntity>(
                e => BypassTenantFilter || (CurrentTenantId != null && e.TenantId == CurrentTenantId)));
        }
        else if (type == typeof(Role))
        {
            // System roles (no tenant) are shared by every tenant, except platform roles such as SuperAdmin.
            builder.HasQueryFilter(QueryFilters.Tenant, Cast<Role, TEntity>(
                e => BypassTenantFilter
                     || (e.TenantId == null && !e.IsPlatformRole)
                     || (CurrentTenantId != null && e.TenantId == CurrentTenantId)));
        }
        else if (typeof(ITenantOptional).IsAssignableFrom(type))
        {
            // Platform-level rows (TenantId == null) are visible only to platform/system scopes.
            builder.HasQueryFilter(QueryFilters.Tenant, Cast<ITenantOptional, TEntity>(
                e => BypassTenantFilter || (CurrentTenantId != null && e.TenantId == CurrentTenantId)));
        }

        if (typeof(ICompanyScoped).IsAssignableFrom(type))
        {
            builder.HasQueryFilter(QueryFilters.Company, Cast<ICompanyScoped, TEntity>(
                e => BypassTenantFilter || CurrentCompanyIds.Contains(e.CompanyId)));
        }
    }

    private static Expression<Func<TEntity, bool>> BuildSoftDeleteFilter<TEntity>()
    {
        var parameter = Expression.Parameter(typeof(TEntity), "e");
        var isDeleted = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
        return Expression.Lambda<Func<TEntity, bool>>(Expression.Not(isDeleted), parameter);
    }

    /// <summary>
    /// Rewrites a filter written against an interface (or base type) so it applies to the concrete entity type,
    /// replacing interface member access with the entity's own properties.
    /// </summary>
    private static Expression<Func<TEntity, bool>> Cast<TSource, TEntity>(Expression<Func<TSource, bool>> filter)
    {
        var parameter = Expression.Parameter(typeof(TEntity), filter.Parameters[0].Name);
        var body = new ParameterRebinder(filter.Parameters[0], parameter).Visit(filter.Body)!;
        return Expression.Lambda<Func<TEntity, bool>>(body, parameter);
    }

    private sealed class ParameterRebinder : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ParameterRebinder(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            // e.TenantId (interface member) -> ((TEntity)e).TenantId (concrete property)
            if (node.Expression == _from)
            {
                var property = _to.Type.GetProperty(node.Member.Name, BindingFlags.Public | BindingFlags.Instance)
                               ?? throw new InvalidOperationException(string.Format(TenancyMessages.HasNoPropertyFormat, _to.Type.Name, node.Member.Name));
                return Expression.Property(_to, property);
            }

            return base.VisitMember(node);
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : node;
    }
}
