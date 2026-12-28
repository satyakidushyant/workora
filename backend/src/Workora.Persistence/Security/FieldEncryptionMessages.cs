namespace Workora.Persistence.Security;

/// <summary>What an operator reads when the encryption key is missing or wrong.</summary>
public static class FieldEncryptionMessages
{
    /// <summary>No key is set.</summary>
    public const string KeyMissing = "FieldEncryption:Key is not set. Bank and identity numbers are encrypted with it, so Workora cannot start without it. " +
        "For a new installation, run Workora.API with --generate-encryption-key, keep the key somewhere safe and set it. " +
        "For an existing one, set the key it was using: the numbers cannot be read with any other.";

    /// <summary>The key is not 32 bytes of base64.</summary>
    public const string KeyMalformed = "FieldEncryption:Key and FieldEncryption:PreviousKey must be base64 of 32 bytes, as --generate-encryption-key prints.";

    /// <summary>The data is under another key.</summary>
    public const string WrongKey = "The database has bank or identity numbers encrypted with another key. Set FieldEncryption:Key to the key they were encrypted with, " +
        "or, when changing keys, set FieldEncryption:PreviousKey to it.";

    /// <summary>The conversion at startup failed.</summary>
    public const string UpgradeFailed = "Stored bank and identity numbers could not be encrypted, so Workora did not start. Nothing was changed.";

    /// <summary>A stored value does not decrypt.</summary>
    public const string Damaged = "An encrypted bank or identity number is damaged: it was changed outside Workora.";
}
