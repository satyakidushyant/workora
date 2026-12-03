using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Workora.Domain.Enums;

namespace Workora.Application.Common.Security;

/// <summary>
/// Masks every <see cref="SensitiveDataAttribute"/> property in an object graph, in place.
/// </summary>
public static class SensitiveDataMasker
{
    private const int MaxDepth = 10;
    private static readonly ConcurrentDictionary<Type, TypePlan> Plans = new();

    /// <summary>Masks the sensitive properties reachable from <paramref name="root"/>.</summary>
    /// <param name="root">The response object.</param>
    public static void Mask(object? root) =>
        Walk(root, new HashSet<object>(ReferenceEqualityComparer.Instance), 0);

    /// <summary>Returns the masked form of a value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="mask">The mask kind.</param>
    /// <returns>The masked value.</returns>
    public static string Apply(string? value, SensitiveMask mask)
    {
        if (string.IsNullOrEmpty(value) || mask == SensitiveMask.Hidden)
        {
            return string.Empty;
        }

        return value.Length <= 4 ? new string('*', value.Length) : new string('*', value.Length - 4) + value[^4..];
    }

    private static void Walk(object? node, HashSet<object> seen, int depth)
    {
        if (node is null || depth > MaxDepth || node is string || node.GetType().IsValueType || !seen.Add(node))
        {
            return;
        }

        if (node is IEnumerable items)
        {
            foreach (var item in items)
            {
                Walk(item, seen, depth + 1);
            }

            return;
        }

        var plan = Plans.GetOrAdd(node.GetType(), BuildPlan);
        foreach (var (property, mask) in plan.Sensitive)
        {
            property.SetValue(node, Apply(property.GetValue(node) as string, mask));
        }

        foreach (var property in plan.Children)
        {
            Walk(property.GetValue(node), seen, depth + 1);
        }
    }

    private static TypePlan BuildPlan(Type type)
    {
        var sensitive = new List<(PropertyInfo, SensitiveMask)>();
        var children = new List<PropertyInfo>();
        if (IsFrameworkType(type))
        {
            return new TypePlan(sensitive, children);
        }

        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!property.CanRead || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var attribute = property.GetCustomAttribute<SensitiveDataAttribute>();
            if (attribute is not null && property.PropertyType == typeof(string) && property.SetMethod is not null)
            {
                sensitive.Add((property, attribute.Mask));
            }
            else if (!property.PropertyType.IsValueType && property.PropertyType != typeof(string))
            {
                children.Add(property);
            }
        }

        return new TypePlan(sensitive, children);
    }

    private static bool IsFrameworkType(Type type) =>
        type.Namespace is { } ns && (ns.StartsWith("System", StringComparison.Ordinal) || ns.StartsWith("Microsoft", StringComparison.Ordinal))
        && !type.IsGenericType;

    private sealed record TypePlan(List<(PropertyInfo Property, SensitiveMask Mask)> Sensitive, List<PropertyInfo> Children);
}
