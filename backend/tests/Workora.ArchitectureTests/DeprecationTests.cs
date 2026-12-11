using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.API.Middleware;
using Microsoft.Extensions.Logging.Abstractions;
using Workora.Application.Common.Interfaces;

namespace Workora.ArchitectureTests;

/// <summary>Endpoints being retired announce it with Deprecation and Sunset headers, then answer 410 (NFR-SEC.9).</summary>
public class DeprecationTests
{
    private static readonly DeprecatedAttribute Sample = new("2026-12-10", "2027-06-30", "/api/v1/organizations/{uuid}");

    [Fact]
    public void Every_deprecated_endpoint_has_valid_dates_and_an_api_successor()
    {
        var controllers = typeof(DeprecatedAttribute).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);
        var marked = controllers.SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Cast<MemberInfo>().Append(c))
            .SelectMany(m => m.GetCustomAttributes<DeprecatedAttribute>(true).Select(a => (Member: m, Attribute: a)))
            .ToList();

        marked.Where(x => x.Attribute.Successor != null && !x.Attribute.Successor.StartsWith("/api/", StringComparison.Ordinal))
            .Select(x => x.Member.Name).Should().BeEmpty();
    }

    [Fact]
    public void Headers_follow_the_rfcs()
    {
        Sample.DeprecationHeader.Should().Be("@1796860800");
        Sample.SunsetHeader.Should().Be("Wed, 30 Jun 2027 00:00:00 GMT");
        Sample.LinkHeader.Should().Be("</api/v1/organizations/{uuid}>; rel=\"successor-version\"");
    }

    [Fact]
    public void A_sunset_before_the_deprecation_is_refused()
    {
        var act = () => new DeprecatedAttribute("2027-06-30", "2026-12-10");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task Before_the_sunset_the_call_runs_and_carries_the_headers()
    {
        var (http, starting) = Context(new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.Zero));
        var ran = false;

        await Middleware(http, () => ran = true);
        await starting.Fire();

        ran.Should().BeTrue();
        http.Response.Headers["Deprecation"].ToString().Should().Be(Sample.DeprecationHeader);
        http.Response.Headers["Sunset"].ToString().Should().Be(Sample.SunsetHeader);
        http.Response.Headers["Link"].ToString().Should().Be(Sample.LinkHeader);
    }

    [Fact]
    public async Task From_the_sunset_the_call_gets_410_and_does_not_run()
    {
        var (http, _) = Context(new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero));
        var ran = false;

        await Middleware(http, () => ran = true);

        ran.Should().BeFalse();
        http.Response.StatusCode.Should().Be(StatusCodes.Status410Gone);
        http.Response.Body.Position = 0;
        var body = await new StreamReader(http.Response.Body).ReadToEndAsync();
        body.Should().Contain("ENDPOINT_RETIRED").And.Contain("retired on 30 Jun 2027").And.Contain("/api/v1/organizations/{uuid}");
    }

    private static DateTimeOffset _now;

    private static Task Middleware(HttpContext http, Action ran) =>
        new DeprecationMiddleware(_ => { ran(); return Task.CompletedTask; }, new FixedClock(_now), NullLogger<DeprecationMiddleware>.Instance).InvokeAsync(http);

    private static (DefaultHttpContext Http, StartingFeature Starting) Context(DateTimeOffset now)
    {
        _now = now;
        var http = new DefaultHttpContext();
        http.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(Sample), "deprecated"));
        var starting = new StartingFeature();
        http.Features.Set<IHttpResponseFeature>(starting);
        http.Response.Body = new MemoryStream();
        return (http, starting);
    }

    private sealed record FixedClock(DateTimeOffset UtcNow) : IDateTimeProvider;

    /// <summary>Records OnStarting callbacks so the test can fire them.</summary>
    private sealed class StartingFeature : HttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _callbacks = new();

        public override void OnStarting(Func<object, Task> callback, object state) => _callbacks.Add((callback, state));

        public async Task Fire()
        {
            foreach (var (callback, state) in _callbacks)
            {
                await callback(state);
            }
        }
    }
}
