using System.Net;
using FluentAssertions;
using Workora.Application.Common.Security;

namespace Workora.Application.UnitTests.Common.Security;

/// <summary>The caller's address and browser behind the web apps' server (FR-03.6): headers count only from a trusted proxy.</summary>
public class ClientAddressResolverTests
{
    private const string Browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0 Safari/537.36";
    private static readonly IReadOnlyList<IPNetwork> Default = ClientAddressResolver.ParseTrusted(null);

    [Fact]
    public void A_trusted_proxy_passes_on_the_browsers_address_and_user_agent()
    {
        var bff = IPAddress.Loopback;

        ClientAddressResolver.IpAddress(bff, "203.0.113.7, 10.0.0.2", Default).Should().Be("203.0.113.7");
        ClientAddressResolver.UserAgent(bff, "node", Browser, Default).Should().Be(Browser);
    }

    [Fact]
    public void An_untrusted_caller_cannot_choose_its_address_or_user_agent()
    {
        var stranger = IPAddress.Parse("198.51.100.20");

        ClientAddressResolver.IpAddress(stranger, "1.2.3.4", Default).Should().Be("198.51.100.20");
        ClientAddressResolver.UserAgent(stranger, "curl/8.5.0", Browser, Default).Should().Be("curl/8.5.0");
    }

    [Fact]
    public void The_default_trusts_loopback_only_including_ipv6_and_mapped_addresses()
    {
        ClientAddressResolver.IsTrusted(IPAddress.Parse("127.0.0.1"), Default).Should().BeTrue();
        ClientAddressResolver.IsTrusted(IPAddress.IPv6Loopback, Default).Should().BeTrue();
        ClientAddressResolver.IsTrusted(IPAddress.Parse("::ffff:127.0.0.1"), Default).Should().BeTrue();
        ClientAddressResolver.IsTrusted(IPAddress.Parse("10.0.0.5"), Default).Should().BeFalse();
        ClientAddressResolver.IsTrusted(null, Default).Should().BeFalse();
    }

    [Fact]
    public void A_configured_list_with_addresses_and_networks_replaces_the_default()
    {
        var trusted = ClientAddressResolver.ParseTrusted(new[] { "10.0.0.0/8", " 192.168.1.10 ", "not-an-address", "" });

        ClientAddressResolver.IsTrusted(IPAddress.Parse("10.20.30.40"), trusted).Should().BeTrue();
        ClientAddressResolver.IsTrusted(IPAddress.Parse("192.168.1.10"), trusted).Should().BeTrue();
        ClientAddressResolver.IsTrusted(IPAddress.Parse("192.168.1.11"), trusted).Should().BeFalse();
        ClientAddressResolver.IsTrusted(IPAddress.Loopback, trusted).Should().BeFalse();
    }

    [Fact]
    public void A_list_with_nothing_valid_falls_back_to_loopback()
    {
        var trusted = ClientAddressResolver.ParseTrusted(new[] { "nonsense" });

        ClientAddressResolver.IsTrusted(IPAddress.Loopback, trusted).Should().BeTrue();
    }

    [Theory]
    [InlineData("203.0.113.7:51234", "203.0.113.7")]
    [InlineData("[2001:db8::1]:443", "2001:db8::1")]
    [InlineData("2001:db8::1", "2001:db8::1")]
    [InlineData("<script>, 203.0.113.7", "127.0.0.1")]
    [InlineData("", "127.0.0.1")]
    [InlineData(null, "127.0.0.1")]
    public void Only_a_valid_first_forwarded_address_is_used(string? header, string expected)
    {
        ClientAddressResolver.IpAddress(IPAddress.Loopback, header, Default).Should().Be(expected);
    }

    [Fact]
    public void A_trusted_proxy_without_the_browser_header_keeps_its_own_user_agent()
    {
        ClientAddressResolver.UserAgent(IPAddress.Loopback, "node", "  ", Default).Should().Be("node");
    }

    [Fact]
    public void A_mapped_connection_address_is_shown_as_ipv4()
    {
        ClientAddressResolver.IpAddress(IPAddress.Parse("::ffff:198.51.100.20"), null, Default).Should().Be("198.51.100.20");
    }
}
