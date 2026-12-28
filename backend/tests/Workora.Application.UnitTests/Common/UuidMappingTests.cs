using AutoMapper;
using AutoMapper.Internal;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Workora.Application.Features.Employees.Mappings;

namespace Workora.Application.UnitTests.Common;

/// <summary>AutoMapper reports an int key mapped to a uuid only when the map runs, so the profiles are checked here (FR-AC.17).</summary>
public class UuidMappingTests
{
    [Fact]
    public void No_profile_maps_a_key_to_a_uuid()
    {
        var configuration = new MapperConfiguration(c => c.AddMaps(typeof(EmployeeMappingProfile).Assembly), NullLoggerFactory.Instance);
        var maps = configuration.Internal().GetAllTypeMaps();
        maps.Should().NotBeEmpty();

        static bool Is<T>(Type? type) => type != null && (Nullable.GetUnderlyingType(type) ?? type) == typeof(T);
        var members = maps.SelectMany(m => m.PropertyMaps
            .Where(p => !p.Ignored && m.ConstructorMap?.CtorParams.Any(c => string.Equals(c.DestinationName, p.DestinationName, StringComparison.OrdinalIgnoreCase)) != true)
            .Select(p => (Map: m, Name: p.DestinationName, From: p.SourceType, To: p.DestinationType)));
        var parameters = maps.Where(m => m.ConstructorMap != null).SelectMany(m => m.ConstructorMap!.CtorParams
            .Select(p => (Map: m, Name: p.DestinationName, From: (Type?)p.SourceType, To: p.DestinationType)));

        members.Select(x => (x.Map, x.Name, From: (Type?)x.From, x.To)).Concat(parameters)
            .Where(x => Is<int>(x.From) && Is<Guid>(x.To))
            .Select(x => $"{x.Map.SourceType.Name} -> {x.Map.DestinationType.Name}.{x.Name}")
            .Should().BeEmpty();
    }
}
