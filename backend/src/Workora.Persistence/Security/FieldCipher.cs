using System.Security.Cryptography;
using System.Text;

namespace Workora.Persistence.Security;

/// <summary>The encryption key is missing or wrong. The API must not start or save anything with it (FR-13.3).</summary>
public sealed class FieldEncryptionException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="FieldEncryptionException"/> class.</summary>
    /// <param name="message">What is wrong and how to fix it; never the key or a value.</param>
    /// <param name="innerException">The cause, if any.</param>
    public FieldEncryptionException(string message, Exception? innerException = null) : base(message, innerException) { }
}

/// <summary>
/// Encrypts bank and identity numbers with AES-256-GCM (FR-13.3, NFR-DATA.2). Stored as <c>enc:{key id}:{base64 of nonce, tag, ciphertext}</c>.
/// The nonce is an HMAC of the field and the value, so equal values of a field encrypt alike: unique indexes and "already used" checks
/// keep working, and a nonce never repeats for two different values. What shows without the key is only that two rows hold the same number.
/// </summary>
public sealed class FieldCipher
{
    /// <summary>Starts every encrypted value.</summary>
    public const string Prefix = "enc:";

    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly Keys _current;
    private readonly Keys? _previous;

    private FieldCipher(Keys current, Keys? previous)
    {
        _current = current;
        _previous = previous;
    }

    /// <summary>What every value encrypted with the current key starts with.</summary>
    public string CurrentPrefix => $"{Prefix}{_current.Id}:";

    /// <summary>Reads the keys: base64 of 32 bytes each.</summary>
    /// <param name="key">The key used from now on.</param>
    /// <param name="previousKey">The key used before, while changing keys; values under it are still read.</param>
    /// <returns>The cipher.</returns>
    /// <exception cref="FieldEncryptionException">A key is missing or malformed.</exception>
    public static FieldCipher Create(string? key, string? previousKey = null)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new FieldEncryptionException(FieldEncryptionMessages.KeyMissing);
        return new FieldCipher(Keys.From(key), string.IsNullOrWhiteSpace(previousKey) ? null : Keys.From(previousKey));
    }

    /// <summary>Makes a new random key.</summary>
    /// <returns>The key as base64.</returns>
    public static string GenerateKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(KeySize));

    /// <summary>Encrypts a value.</summary>
    /// <param name="field">The field it belongs to (see <see cref="EncryptedFields"/>); a value can't be moved to another field.</param>
    /// <param name="value">The value.</param>
    /// <returns>The text to store.</returns>
    public string Encrypt(string field, string value)
    {
        var name = Encoding.UTF8.GetBytes(field);
        var plain = Encoding.UTF8.GetBytes(value);
        var nonce = HMACSHA256.HashData(_current.Nonce, (byte[])[.. name, 0, .. plain]).AsSpan(0, NonceSize);
        var output = new byte[NonceSize + TagSize + plain.Length];
        nonce.CopyTo(output);
        using var aes = new AesGcm(_current.Encryption, TagSize);
        aes.Encrypt(nonce, plain, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize), name);
        return CurrentPrefix + Convert.ToBase64String(output);
    }

    /// <summary>Decrypts a stored value; one that was never encrypted is returned as it is.</summary>
    /// <param name="field">The field it belongs to.</param>
    /// <param name="stored">The stored text.</param>
    /// <returns>The value.</returns>
    /// <exception cref="FieldEncryptionException">It was encrypted with another key, or was changed in the database.</exception>
    public string Decrypt(string field, string stored)
    {
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal)) return stored;
        var parts = stored.Split(':', 3);
        var keys = parts.Length < 3 ? null : parts[1] == _current.Id ? _current : parts[1] == _previous?.Id ? _previous : null;
        if (keys == null) throw new FieldEncryptionException(FieldEncryptionMessages.WrongKey);
        try
        {
            var input = Convert.FromBase64String(parts[2]);
            var plain = new byte[input.Length - NonceSize - TagSize];
            using var aes = new AesGcm(keys.Encryption, TagSize);
            aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize + TagSize), input.AsSpan(NonceSize, TagSize), plain, Encoding.UTF8.GetBytes(field));
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception e) when (e is CryptographicException or FormatException or OverflowException or ArgumentException)
        {
            throw new FieldEncryptionException(FieldEncryptionMessages.Damaged, e);
        }
    }

    private sealed record Keys(string Id, byte[] Encryption, byte[] Nonce)
    {
        public static Keys From(string text)
        {
            var bytes = new byte[KeySize + 1];
            if (!Convert.TryFromBase64String(text.Trim(), bytes, out var length) || length != KeySize)
                throw new FieldEncryptionException(FieldEncryptionMessages.KeyMalformed);
            var master = bytes[..KeySize];
            return new Keys(Convert.ToHexStringLower(Derive(master, "id", 4)), Derive(master, "encrypt", KeySize), Derive(master, "nonce", KeySize));
        }

        private static byte[] Derive(byte[] master, string purpose, int size) =>
            HKDF.DeriveKey(HashAlgorithmName.SHA256, master, size, info: Encoding.UTF8.GetBytes("workora-field-" + purpose));
    }
}
