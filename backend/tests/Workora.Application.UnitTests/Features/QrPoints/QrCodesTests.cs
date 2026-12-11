using FluentAssertions;
using Workora.Application.Features.QrPoints.Common;
using Workora.Shared.Constants.Domain;
using Xunit;

namespace Workora.Application.UnitTests.Features.QrPoints;

/// <summary>The changing codes of QR points (FR-17.6).</summary>
public class QrCodesTests
{
    private static readonly Guid Point = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
    private static readonly byte[] Key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
    private static readonly byte[] OtherKey = Enumerable.Range(2, 32).Select(i => (byte)i).ToArray();

    // 2027-03-02 09:00:00 UTC is a window boundary (Unix seconds divisible by 30).
    private static readonly DateTimeOffset Start = new(2027, 3, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly long Window = Start.ToUnixTimeSeconds() / QrPointLimits.WindowSeconds;

    [Fact]
    public void A_code_reads_back_to_its_point_and_window_and_is_genuine_with_its_key()
    {
        var code = QrCodes.Make(Point, Window, Key);

        var parts = QrCodes.Read(code);

        parts.Should().NotBeNull();
        parts!.Uuid.Should().Be(Point);
        parts.Window.Should().Be(Window);
        QrCodes.IsGenuine(parts, Key).Should().BeTrue();
        QrCodes.IsGenuine(parts, OtherKey).Should().BeFalse();
    }

    [Fact]
    public void A_code_has_the_uuid_the_window_and_a_16_byte_mac()
    {
        var segments = QrCodes.Make(Point, Window, Key).Split('.');

        segments.Should().HaveCount(3);
        segments[0].Should().HaveLength(22);
        segments[1].Should().Be(Window.ToString());
        segments[2].Should().HaveLength(22);
        QrCodes.Make(Point, Window, Key).Should().Be(QrCodes.Make(Point, Window, Key));
        QrCodes.Make(Point, Window + 1, Key).Should().NotBe(QrCodes.Make(Point, Window, Key));
    }

    [Fact]
    public void A_changed_window_point_or_mac_is_not_genuine()
    {
        var segments = QrCodes.Make(Point, Window, Key).Split('.');
        var otherPoint = QrCodes.Make(Guid.NewGuid(), Window, Key).Split('.')[0];
        var flipped = (segments[2][0] == 'A' ? 'B' : 'A') + segments[2][1..];

        QrCodes.IsGenuine(QrCodes.Read($"{segments[0]}.{Window + 1}.{segments[2]}")!, Key).Should().BeFalse();
        QrCodes.IsGenuine(QrCodes.Read($"{otherPoint}.{segments[1]}.{segments[2]}")!, Key).Should().BeFalse();
        QrCodes.IsGenuine(QrCodes.Read($"{segments[0]}.{segments[1]}.{flipped}")!, Key).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-code")]
    [InlineData("a.b")]
    [InlineData("a.b.c.d")]
    public void Malformed_codes_are_not_read(string? code) => QrCodes.Read(code).Should().BeNull();

    [Fact]
    public void Codes_with_a_wrong_window_or_part_length_are_not_read()
    {
        var s = QrCodes.Make(Point, Window, Key).Split('.');

        QrCodes.Read($"{s[0]}.-{s[1]}.{s[2]}").Should().BeNull();
        QrCodes.Read($"{s[0]}.+{s[1]}.{s[2]}").Should().BeNull();
        QrCodes.Read($"{s[0]}.0{s[1]}.{s[2]}").Should().BeNull("only one spelling of a window is taken");
        QrCodes.Read($"{s[0]}..{s[2]}").Should().BeNull();
        QrCodes.Read($"{s[0]}.1234567890123.{s[2]}").Should().BeNull();
        QrCodes.Read($"{s[0]}.{s[1]}.{s[2]}A").Should().BeNull();
        QrCodes.Read($"{s[0][..21]}.{s[1]}.{s[2]}").Should().BeNull();
        QrCodes.Read($"{s[0]}.{s[1]}.{s[2][..21]}=").Should().BeNull();
        QrCodes.Read($"{s[0]}.{s[1]}.{s[2][..21]}+").Should().BeNull();
        QrCodes.Read(new string('a', QrPointLimits.CodeMaxLength + 1)).Should().BeNull();
    }

    [Fact]
    public void Surrounding_spaces_are_ignored() =>
        QrCodes.Read("  " + QrCodes.Make(Point, Window, Key) + " ").Should().NotBeNull();

    [Fact]
    public void Moments_fall_in_30_second_windows_that_end_on_the_boundary()
    {
        QrCodes.WindowOf(Start).Should().Be(Window);
        QrCodes.WindowOf(Start.AddSeconds(29.9)).Should().Be(Window);
        QrCodes.WindowOf(Start.AddSeconds(30)).Should().Be(Window + 1);
        QrCodes.WindowOf(Start.AddTicks(-1)).Should().Be(Window - 1);
        QrCodes.EndOf(Window).Should().Be(Start.AddSeconds(30));
    }

    [Fact]
    public void A_code_is_taken_in_its_window_and_the_next_one_only()
    {
        QrCodes.IsCurrent(Window, Start).Should().BeTrue();
        QrCodes.IsCurrent(Window, Start.AddSeconds(29)).Should().BeTrue();
        QrCodes.IsCurrent(Window, Start.AddSeconds(30)).Should().BeTrue("one window back is still taken");
        QrCodes.IsCurrent(Window, Start.AddSeconds(59)).Should().BeTrue();
        QrCodes.IsCurrent(Window, Start.AddSeconds(60)).Should().BeFalse();
        QrCodes.IsCurrent(Window, Start.AddSeconds(-1)).Should().BeFalse("a code from a later window than the server's is refused");
        QrCodes.IsCurrent(Window + 1, Start).Should().BeFalse();
    }

    [Fact]
    public void Display_keys_start_with_wkq_and_match_only_their_own_hash()
    {
        var (key, prefix, hash) = QrPointKeys.Issue();
        var (other, _, _) = QrPointKeys.Issue();

        key.Should().StartWith("wkq_" + prefix + "_");
        prefix.Should().HaveLength(QrPointLimits.KeyPrefixLength);
        hash.Should().HaveLength(QrPointLimits.KeyHashLength);
        QrPointKeys.PrefixOf(key).Should().Be(prefix);
        QrPointKeys.PrefixOf("wkd_" + key[4..]).Should().BeNull("a device key is not a display key");
        QrPointKeys.Matches(key, hash).Should().BeTrue();
        QrPointKeys.Matches(other, hash).Should().BeFalse();
    }
}
