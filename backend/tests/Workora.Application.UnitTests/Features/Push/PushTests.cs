using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Workora.Application.Features.Push.Commands;
using Workora.Application.Features.Push.Common;
using Workora.Application.Features.Push.Validators;
using Workora.Domain.Entities;
using Workora.Infrastructure.Push;
using Xunit;

namespace Workora.Application.UnitTests.Features.Push;

public class PushTests
{
    /// <summary>What a browser does with a message (RFC 8291 / RFC 8188), written apart from the server code.</summary>
    private static byte[] BrowserDecrypt(byte[] body, ECDiffieHellman browser, byte[] auth)
    {
        var salt = body[..16];
        var idLength = body[20];
        var serverPublic = body[21..(21 + idLength)];
        var record = body[(21 + idLength)..];
        var browserPublic = WebPushCrypto.PublicBytes(browser.ExportParameters(false));

        using var server = ECDiffieHellman.Create(WebPushCrypto.Point(serverPublic));
        var secret = browser.DeriveRawSecretAgreement(server.PublicKey);
        var info = Encoding.ASCII.GetBytes("WebPush: info\0").Concat(browserPublic).Concat(serverPublic).ToArray();
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, 32, auth, info);
        var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        var plain = new byte[record.Length - 16];
        using (var aes = new AesGcm(cek, 16)) aes.Decrypt(nonce, record[..^16], record[^16..], plain);
        var end = Array.LastIndexOf(plain, (byte)2);
        end.Should().BeGreaterThanOrEqualTo(0, "the last record ends with the 0x02 delimiter");
        return plain[..end];
    }

    [Fact]
    public void A_browser_can_read_the_message_and_each_message_has_its_own_salt_and_server_key()
    {
        using var browser = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var auth = RandomNumberGenerator.GetBytes(16);
        var browserPublic = WebPushCrypto.PublicBytes(browser.ExportParameters(false));
        var payload = Encoding.UTF8.GetBytes("{\"title\":\"Leave approved ✓\"}");

        var first = WebPushCrypto.Encrypt(payload, browserPublic, auth);
        var second = WebPushCrypto.Encrypt(payload, browserPublic, auth);

        BrowserDecrypt(first, browser, auth).Should().Equal(payload);
        BrowserDecrypt(second, browser, auth).Should().Equal(payload);
        first[..16].Should().NotEqual(second[..16]);
        first[21..86].Should().NotEqual(second[21..86]);
        (first[16] << 24 | first[17] << 16 | first[18] << 8 | first[19]).Should().Be(4096);
        first[20].Should().Be(65);
    }

    [Fact]
    public void The_wrong_auth_secret_cannot_read_the_message()
    {
        using var browser = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushCrypto.Encrypt(new byte[] { 1, 2, 3 }, WebPushCrypto.PublicBytes(browser.ExportParameters(false)), RandomNumberGenerator.GetBytes(16));
        var act = () => BrowserDecrypt(body, browser, RandomNumberGenerator.GetBytes(16));
        act.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void The_vapid_token_is_signed_with_the_key_and_names_the_push_service()
    {
        var (publicKey, privateKey) = WebPushCrypto.GenerateVapidKeys();
        WebPushCrypto.ValidKeys(publicKey, privateKey).Should().BeTrue();
        var expires = DateTimeOffset.FromUnixTimeSeconds(1_900_000_000);

        var header = WebPushCrypto.VapidAuthorization("https://fcm.googleapis.com", "mailto:hr@acme.test", publicKey, privateKey, expires);

        header.Should().StartWith("vapid t=").And.EndWith($", k={publicKey}");
        var jwt = header["vapid t=".Length..header.IndexOf(", k=", StringComparison.Ordinal)];
        var parts = jwt.Split('.');
        parts.Should().HaveCount(3);
        var claims = JsonDocument.Parse(WebPushCrypto.FromBase64Url(parts[1])).RootElement;
        claims.GetProperty("aud").GetString().Should().Be("https://fcm.googleapis.com");
        claims.GetProperty("sub").GetString().Should().Be("mailto:hr@acme.test");
        claims.GetProperty("exp").GetInt64().Should().Be(1_900_000_000);

        var pub = WebPushCrypto.FromBase64Url(publicKey);
        using var verify = ECDsa.Create(WebPushCrypto.Point(pub));
        verify.VerifyData(Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), WebPushCrypto.FromBase64Url(parts[2]), HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation).Should().BeTrue();
    }

    [Fact]
    public void Mismatched_or_missing_keys_turn_push_off()
    {
        var (publicKey, _) = WebPushCrypto.GenerateVapidKeys();
        var (_, otherPrivate) = WebPushCrypto.GenerateVapidKeys();
        WebPushCrypto.ValidKeys(publicKey, otherPrivate).Should().BeFalse();
        WebPushCrypto.ValidKeys(null, null).Should().BeFalse();
        WebPushCrypto.ValidKeys("not-a-key", "nope").Should().BeFalse();
        new WebPushSender(new PushSettings(), NullLogger<WebPushSender>.Instance).IsConfigured.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/abc", false, true)]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/abc", false, true)]
    [InlineData("https://db5p.notify.windows.com/w/?token=abc", false, true)]
    [InlineData("https://web.push.apple.com/abc", false, true)]
    [InlineData("https://notify.windows.com.evil.test/abc", false, false)]
    [InlineData("https://evilnotify.windows.com/abc", false, false)]
    [InlineData("http://fcm.googleapis.com/fcm/send/abc", false, false)]
    [InlineData("https://fcm.googleapis.com:8443/fcm/send/abc", false, false)]
    [InlineData("https://user@fcm.googleapis.com/abc", false, false)]
    [InlineData("https://10.0.0.5/abc", false, false)]
    [InlineData("http://127.0.0.1:9000/push/1", false, false)]
    [InlineData("http://127.0.0.1:9000/push/1", true, true)]
    [InlineData("http://192.168.1.4:9000/push/1", true, false)]
    public void Only_known_push_services_are_accepted(string endpoint, bool loopback, bool accepted)
    {
        var (publicKey, privateKey) = WebPushCrypto.GenerateVapidKeys();
        var sender = new WebPushSender(new PushSettings { PublicKey = publicKey, PrivateKey = privateKey, AllowLoopback = loopback }, NullLogger<WebPushSender>.Instance);
        sender.IsConfigured.Should().BeTrue();
        sender.AcceptsEndpoint(endpoint).Should().Be(accepted);
    }

    [Fact]
    public void The_payload_is_short_and_only_opens_pages_of_workora()
    {
        var json = JsonDocument.Parse(PushPayload.Create(new string('t', 300), "Line one\n\nline   two " + new string('x', 600), "https://evil.test/", "n-1")).RootElement;
        json.GetProperty("title").GetString()!.Length.Should().Be(120);
        json.GetProperty("body").GetString()!.Should().StartWith("Line one line two").And.EndWith("…");
        json.GetProperty("body").GetString()!.Length.Should().Be(400);
        json.GetProperty("url").GetString().Should().Be("/app/notifications");
        JsonDocument.Parse(PushPayload.Create("T", "B", "//evil.test", "n")).RootElement.GetProperty("url").GetString().Should().Be("/app/notifications");
        JsonDocument.Parse(PushPayload.Create("T", "B", "/app/my/leave", "n")).RootElement.GetProperty("url").GetString().Should().Be("/app/my/leave");
    }

    [Fact]
    public void A_subscription_needs_an_address_and_browser_keys()
    {
        using var browser = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var key = WebPushCrypto.Base64Url(WebPushCrypto.PublicBytes(browser.ExportParameters(false)));
        var auth = WebPushCrypto.Base64Url(RandomNumberGenerator.GetBytes(16));
        var v = new SubscribePushCommandValidator();

        v.Validate(new SubscribePushCommand("https://fcm.googleapis.com/fcm/send/a", key, auth, "Chrome on Windows")).IsValid.Should().BeTrue();
        v.Validate(new SubscribePushCommand("https://fcm.googleapis.com/fcm/send/a", key + "==", auth + "==", null)).IsValid.Should().BeTrue();
        v.Validate(new SubscribePushCommand("", key, auth, null)).IsValid.Should().BeFalse();
        v.Validate(new SubscribePushCommand("https://fcm.googleapis.com/fcm/send/a", key[..40], auth, null)).IsValid.Should().BeFalse();
        v.Validate(new SubscribePushCommand("https://fcm.googleapis.com/fcm/send/a", key, "short", null)).IsValid.Should().BeFalse();
        v.Validate(new SubscribePushCommand("https://fcm.googleapis.com/fcm/send/a", key, auth, new string('x', 101))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Renewing_a_device_keeps_its_name_unless_given_a_new_one()
    {
        var device = PushSubscription.Create(4, " https://fcm.googleapis.com/fcm/send/a ", "k1", "a1", "Chrome", DateTimeOffset.UnixEpoch);
        device.Endpoint.Should().Be("https://fcm.googleapis.com/fcm/send/a");
        device.Renew("k2", "a2", null, DateTimeOffset.UnixEpoch.AddDays(1));
        device.Label.Should().Be("Chrome");
        device.P256dh.Should().Be("k2");
        device.SubscribedAt.Should().Be(DateTimeOffset.UnixEpoch.AddDays(1));
    }
}
