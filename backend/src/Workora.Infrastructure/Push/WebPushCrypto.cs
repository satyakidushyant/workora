using System.Security.Cryptography;
using System.Text;

namespace Workora.Infrastructure.Push;

/// <summary>
/// Web Push message encryption (RFC 8291 with the aes128gcm content coding of RFC 8188) and VAPID tokens (RFC 8292),
/// with .NET's own P-256, HKDF and AES-GCM.
/// </summary>
public static class WebPushCrypto
{
    private const int RecordSize = 4096;
    private static readonly byte[] KeyInfoLabel = Encoding.ASCII.GetBytes("WebPush: info\0");
    private static readonly byte[] CekInfo = Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0");
    private static readonly byte[] NonceInfo = Encoding.ASCII.GetBytes("Content-Encoding: nonce\0");

    /// <summary>
    /// The encrypted body for a browser with this public key and auth secret: salt, record size, the server's one-time public key,
    /// then the payload (with its 0x02 padding delimiter) under AES-128-GCM.
    /// </summary>
    public static byte[] Encrypt(byte[] payload, byte[] uaPublic, byte[] authSecret, ECDiffieHellman? serverKey = null, byte[]? salt = null)
    {
        using var own = serverKey == null ? ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256) : null;
        var server = serverKey ?? own!;
        salt ??= RandomNumberGenerator.GetBytes(16);
        var asPublic = PublicBytes(server.ExportParameters(false));

        using var ua = ECDiffieHellman.Create(Point(uaPublic));
        var ecdhSecret = server.DeriveRawSecretAgreement(ua.PublicKey);

        var keyInfo = Concat(KeyInfoLabel, uaPublic, asPublic);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ecdhSecret, 32, authSecret, keyInfo);
        var prk = HKDF.Extract(HashAlgorithmName.SHA256, ikm, salt);
        var cek = HKDF.Expand(HashAlgorithmName.SHA256, prk, 16, CekInfo);
        var nonce = HKDF.Expand(HashAlgorithmName.SHA256, prk, 12, NonceInfo);

        var plain = Concat(payload, new byte[] { 2 });
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(cek, 16)) aes.Encrypt(nonce, plain, cipher, tag);

        var header = new byte[16 + 4 + 1 + asPublic.Length];
        salt.CopyTo(header, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(16, 4), RecordSize);
        header[20] = (byte)asPublic.Length;
        asPublic.CopyTo(header, 21);
        return Concat(header, cipher, tag);
    }

    /// <summary>The Authorization header value for a push service: <c>vapid t=&lt;ES256 JWT&gt;, k=&lt;public key&gt;</c>.</summary>
    public static string VapidAuthorization(string audience, string subject, string publicKey, string privateKey, DateTimeOffset expires)
    {
        var header = Base64Url(Encoding.UTF8.GetBytes("{\"typ\":\"JWT\",\"alg\":\"ES256\"}"));
        var claims = Base64Url(Encoding.UTF8.GetBytes(
            $"{{\"aud\":\"{audience}\",\"exp\":{expires.ToUnixTimeSeconds()},\"sub\":\"{subject.Replace("\"", string.Empty)}\"}}"));
        var signed = $"{header}.{claims}";

        var pub = FromBase64Url(publicKey);
        using var ecdsa = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = FromBase64Url(privateKey),
            Q = new ECPoint { X = pub[1..33], Y = pub[33..65] },
        });
        var signature = ecdsa.SignData(Encoding.ASCII.GetBytes(signed), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return $"vapid t={signed}.{Base64Url(signature)}, k={publicKey}";
    }

    /// <summary>A new VAPID key pair (base64url public and private key).</summary>
    public static (string PublicKey, string PrivateKey) GenerateVapidKeys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var p = key.ExportParameters(true);
        return (Base64Url(PublicBytes(p)), Base64Url(p.D!));
    }

    /// <summary>Whether the key pair is a usable P-256 pair.</summary>
    public static bool ValidKeys(string? publicKey, string? privateKey)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey)) return false;
            var pub = FromBase64Url(publicKey);
            var d = FromBase64Url(privateKey);
            if (pub.Length != 65 || pub[0] != 4 || d.Length != 32) return false;
            using var ecdsa = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = d, Q = new ECPoint { X = pub[1..33], Y = pub[33..65] } });
            var probe = ecdsa.SignData(new byte[] { 1 }, HashAlgorithmName.SHA256);
            return ecdsa.VerifyData(new byte[] { 1 }, probe, HashAlgorithmName.SHA256);
        }
        catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    public static byte[] PublicBytes(ECParameters p) => Concat(new byte[] { 4 }, p.Q.X!, p.Q.Y!);

    public static ECParameters Point(byte[] uncompressed) => new()
    {
        Curve = ECCurve.NamedCurves.nistP256,
        Q = new ECPoint { X = uncompressed[1..33], Y = uncompressed[33..65] },
    };

    public static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] FromBase64Url(string value)
    {
        var s = value.Trim().TrimEnd('=').Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s + new string('=', (4 - s.Length % 4) % 4));
    }

    private static byte[] Concat(params byte[][] parts)
    {
        var all = new byte[parts.Sum(p => p.Length)];
        var at = 0;
        foreach (var p in parts) { p.CopyTo(all, at); at += p.Length; }
        return all;
    }
}
