using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Workora.Domain.Entities;

namespace Workora.Persistence.Security;

/// <summary>The bank and identity numbers that are encrypted in the database (FR-13.3, NFR-DATA.2).</summary>
public static class EncryptedFields
{
    /// <summary>Room for a value of 100 characters once encrypted.</summary>
    public const int MaxStoredLength = 600;

    /// <summary>The fields, by entity. Renaming an entity or a property here makes its stored values unreadable.</summary>
    public static readonly IReadOnlyDictionary<Type, string[]> All = new Dictionary<Type, string[]>
    {
        [typeof(Employee)] = [nameof(Employee.NationalId), nameof(Employee.Pan), nameof(Employee.Uan), nameof(Employee.EsicNumber)],
        [typeof(EmployeeBankDetail)] = [nameof(EmployeeBankDetail.AccountNumber), nameof(EmployeeBankDetail.BranchCode), nameof(EmployeeBankDetail.SwiftCode)],
    };

    /// <summary>The name a field is encrypted under.</summary>
    public static string Name(Type entity, string property) => $"{entity.Name}.{property}";

    /// <summary>Each encrypted column of the model, with the name its field is encrypted under.</summary>
    /// <param name="model">The model.</param>
    /// <returns>Table, column and field name.</returns>
    public static IReadOnlyList<(string Table, string Column, string Field)> Columns(IModel model) =>
        (from item in All
         let entity = model.FindEntityType(item.Key)!
         let table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema())
         from property in item.Value
         select (table.Name, entity.FindProperty(property)!.GetColumnName(table)!, Name(item.Key, property))).ToList();

    /// <summary>Makes EF Core encrypt the fields when saving and decrypt them when reading.</summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <param name="cipher">The cipher.</param>
    internal static void Apply(ModelBuilder modelBuilder, FieldCipher cipher)
    {
        foreach (var (entity, properties) in All)
        {
            foreach (var property in properties)
            {
                var field = Name(entity, property);
                modelBuilder.Entity(entity).Property(property).HasMaxLength(MaxStoredLength)
                    .HasConversion(new ValueConverter<string, string>(v => cipher.Encrypt(field, v), v => cipher.Decrypt(field, v)));
            }
        }
    }
}
