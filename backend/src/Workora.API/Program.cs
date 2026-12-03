    using Workora.Application;
    using Workora.Infrastructure;
    using Workora.Persistence;
    using Workora.Persistence.Seeders;
    using Workora.API.Middleware;
    using Workora.API.Extensions;

    using Microsoft.EntityFrameworkCore;
    using Microsoft.AspNetCore.Authentication.JwtBearer;
    using Microsoft.IdentityModel.Tokens;
    using System.Text;
    using NLog;
    using NLog.Web;
    using Workora.API.Converters;
    using Microsoft.AspNetCore.RateLimiting;
    using System.Threading.RateLimiting;
    using System.Reflection;

    var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
    logger.Debug("init main");

    try
    {
        var builder = WebApplication.CreateBuilder(args);

    // Bind JwtSettings to configuration so infrastructure services can consume them via IOptions<JwtSettings>
    builder.Services.Configure<Workora.Infrastructure.Authentication.JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

        // NLog: Setup NLog for Dependency injection
        builder.Logging.ClearProviders();
        builder.Host.UseNLog();

        // Add services to the container.
        builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new StringSanitizerJsonConverter());
            });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<Workora.Application.Common.Interfaces.ICurrentUserService, Workora.API.Services.CurrentUserService>();
    builder.Services.AddSwaggerGen(c =>
    {
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        c.IncludeXmlComments(xmlPath);
    });

    // Clean Architecture Layers
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddPersistence(builder.Configuration);

    // Authentication
    var jwtSettings = builder.Configuration.GetSection("JwtSettings");
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidAudience = jwtSettings["Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Secret"]!))
            };
        });

    builder.Services.AddWorkoraAuthorization();
    builder.Services.AddHostedService<Workora.API.Services.TenantLifecycleHostedService>();



    builder.Services.AddHealthChecks()
        .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!);

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        // Per-tenant fairness (MultiTenancy_Architecture.md §10): signed-in tenant users share one budget per tenant,
        // platform users get one per user, anonymous callers one per IP. Runs after authentication.
        var tenantLimit = builder.Configuration.GetValue("RateLimiting:TenantPermitPerMinute", 1000);
        var platformLimit = builder.Configuration.GetValue("RateLimiting:PlatformUserPermitPerMinute", 300);
        var anonymousLimit = builder.Configuration.GetValue("RateLimiting:AnonymousPermitPerMinute", 100);
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var (key, limit) = Workora.API.Extensions.RateLimitPartitions.For(context, tenantLimit, platformLimit, anonymousLimit);
            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: key,
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    AutoReplenishment = true,
                    PermitLimit = limit,
                    QueueLimit = 0,
                    Window = TimeSpan.FromMinutes(1)
                });
        });

        // Sign-in attempts: limited per client IP. (A single shared bucket would let one client block sign-in for everyone.)
        var loginLimit = builder.Configuration.GetValue("RateLimiting:LoginPermitPerMinute", 5);
        options.AddPolicy("LoginPolicy", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: "login:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    AutoReplenishment = true,
                    PermitLimit = loginLimit,
                    QueueLimit = 0,
                    Window = TimeSpan.FromMinutes(1)
                }));
    });

    // Configure CORS policy to allow Angular frontend origins in development
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowWorkoraUI", policy =>
        {
            policy.WithOrigins("http://localhost:4200", "https://localhost:4200", "http://localhost:3000", "https://localhost:3000")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<AppDbContext>();
            if (context.Database.IsRelational())
            {
                await DatabaseMigrator.MigrateAsync(context, builder.Configuration);
            }

            var seeder = services.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }
        catch (Exception ex)
        {
            var appLogger = services.GetRequiredService<ILogger<Program>>();
            appLogger.LogError(ex, "An error occurred during database migration or seeding.");
        }
    }

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseMiddleware<RequestResponseLoggingMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();

        app.UseHttpsRedirection();
        
        app.UseCors("AllowWorkoraUI");

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseMiddleware<UserContextMiddleware>();
        app.UseMiddleware<TenantResolutionMiddleware>();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthChecks("/health");

        app.Run();
    }
    catch (Exception exception)
    {
        // NLog: catch setup errors
        logger.Error(exception, "Stopped program because of exception");
        throw;
    }
    finally
    {
        // Ensure to flush and stop internal timers/threads before application-exit (Avoid segmentation fault on Linux)
        NLog.LogManager.Shutdown();
    }
