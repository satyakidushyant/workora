using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Workora.Infrastructure.Services;
using Xunit;

namespace Workora.Application.UnitTests.Features.Emails;

/// <summary>Email links must open the pages the apps actually have (workora-web and workora-admin: /set-password, /reset-password).</summary>
public class AppLinkBuilderTests
{
    private static AppLinkBuilder Builder() => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["App:FrontendBaseUrl"] = "http://localhost:3002/", ["App:AdminBaseUrl"] = "http://localhost:3001" })
        .Build());

    [Fact]
    public void SetPassword_PointsToThePortalsSetPasswordPage()
    {
        Builder().SetPassword("a+b/c=", "owner@globex.test")
            .Should().Be("http://localhost:3002/set-password?token=a%2Bb%2Fc%3D&email=owner%40globex.test");
    }

    [Fact]
    public void ResetPassword_PointsToThePortalsResetPasswordPage()
    {
        Builder().ResetPassword("t", "owner@globex.test")
            .Should().Be("http://localhost:3002/reset-password?token=t&email=owner%40globex.test");
    }

    [Fact]
    public void AdminLinks_PointToTheAdminApp()
    {
        Builder().AdminSetPassword("t", "a@workora.test").Should().StartWith("http://localhost:3001/set-password?");
        Builder().AdminResetPassword("t", "a@workora.test").Should().StartWith("http://localhost:3001/reset-password?");
    }
}
