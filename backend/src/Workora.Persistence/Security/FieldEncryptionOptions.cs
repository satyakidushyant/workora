using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Workora.Persistence.Security;

/// <summary>
/// Carries the cipher in the context options, so every context made from them encrypts, and one made without it fails instead of
/// saving plain numbers.
/// </summary>
public static class FieldEncryptionOptions
{
    /// <summary>The key in the configuration.</summary>
    public const string KeySetting = "FieldEncryption:Key";

    /// <summary>The key used before, in the configuration, while changing keys.</summary>
    public const string PreviousKeySetting = "FieldEncryption:PreviousKey";

    /// <summary>Reads the cipher from the configuration.</summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The cipher.</returns>
    public static FieldCipher ReadCipher(IConfiguration configuration) =>
        FieldCipher.Create(configuration[KeySetting], configuration[PreviousKeySetting]);

    /// <summary>Encrypts bank and identity numbers with this cipher.</summary>
    /// <param name="builder">The options builder.</param>
    /// <param name="cipher">The cipher.</param>
    /// <returns>The same builder.</returns>
    public static DbContextOptionsBuilder UseFieldEncryption(this DbContextOptionsBuilder builder, FieldCipher cipher)
    {
        ((IDbContextOptionsBuilderInfrastructure)builder).AddOrUpdateExtension(new Extension(cipher));
        return builder;
    }

    /// <summary>The cipher of these options.</summary>
    internal static FieldCipher CipherOf(DbContextOptions options) =>
        options.FindExtension<Extension>()?.Cipher ?? throw new FieldEncryptionException(FieldEncryptionMessages.KeyMissing);

    private sealed class Extension(FieldCipher cipher) : IDbContextOptionsExtension
    {
        private ExtensionInfo? _info;

        public FieldCipher Cipher { get; } = cipher;

        public DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);

        public void ApplyServices(IServiceCollection services) { }

        public void Validate(IDbContextOptions options) { }

        // EF Core caches the model, and with it the cipher, per set of services: another key gets its own.
        private sealed class ExtensionInfo(Extension extension) : DbContextOptionsExtensionInfo(extension)
        {
            private readonly string _key = extension.Cipher.CurrentPrefix;

            public override bool IsDatabaseProvider => false;

            public override string LogFragment => "FieldEncryption ";

            public override int GetServiceProviderHashCode() => _key.GetHashCode(StringComparison.Ordinal);

            public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) =>
                other is ExtensionInfo info && ReferenceEquals(((Extension)info.Extension).Cipher, ((Extension)Extension).Cipher);

            public override void PopulateDebugInfo(IDictionary<string, string> debugInfo) => debugInfo["FieldEncryption"] = "on";
        }
    }
}
