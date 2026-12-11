using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Workora.API.Filters;

/// <summary>Shows <see cref="DeprecatedAttribute"/> endpoints as deprecated in Swagger, with their sunset date.</summary>
public sealed class DeprecatedOperationFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var deprecated = context.MethodInfo.GetCustomAttributes(typeof(DeprecatedAttribute), true).OfType<DeprecatedAttribute>().FirstOrDefault()
            ?? context.MethodInfo.DeclaringType?.GetCustomAttributes(typeof(DeprecatedAttribute), true).OfType<DeprecatedAttribute>().FirstOrDefault();
        if (deprecated == null)
        {
            return;
        }

        operation.Deprecated = true;
        var note = $"Deprecated since {deprecated.Since:yyyy-MM-dd}; stops working on {deprecated.Sunset:yyyy-MM-dd}."
            + (deprecated.Successor == null ? string.Empty : $" Use {deprecated.Successor}.");
        operation.Description = string.IsNullOrEmpty(operation.Description) ? note : note + " " + operation.Description;
    }
}
