using System.Reflection;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Swagger generation and UI.
/// </summary>
public static class SwaggerExtensions
{
    /// <summary>
    /// Registers Swagger generation with the API's XML comments.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            c.IncludeXmlComments(xmlPath);
            c.OperationFilter<Workora.API.Filters.DeprecatedOperationFilter>();
        });
        return services;
    }

    /// <summary>
    /// Serves Swagger and the Swagger UI in development only.
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application.</returns>
    public static WebApplication UseSwaggerDocumentation(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        return app;
    }
}
