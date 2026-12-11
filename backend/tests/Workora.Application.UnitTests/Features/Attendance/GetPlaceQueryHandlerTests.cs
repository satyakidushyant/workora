using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Handlers;
using Workora.Application.Features.Attendance.Queries;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Attendance;

/// <summary>The street address on the check-in screen.</summary>
public class GetPlaceQueryHandlerTests
{
    [Fact]
    public async Task An_address_found_is_returned()
    {
        var places = new Mock<IPlaceLookup>();
        places.Setup(p => p.AddressAsync(23.05m, 72.51m, It.IsAny<CancellationToken>())).ReturnsAsync("Thaltej Road, Ahmedabad");

        var result = await new GetPlaceQueryHandler(places.Object).Handle(new GetPlaceQuery(23.05m, 72.51m), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Address.Should().Be("Thaltej Road, Ahmedabad");
    }

    [Fact]
    public async Task No_address_is_not_an_error()
    {
        var places = new Mock<IPlaceLookup>();

        var result = await new GetPlaceQueryHandler(places.Object).Handle(new GetPlaceQuery(1m, 1m), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Address.Should().BeNull();
    }

    [Theory]
    [InlineData(91, 0)]
    [InlineData(0, -181)]
    public async Task A_position_off_the_map_is_refused_without_a_lookup(double lat, double lon)
    {
        var places = new Mock<IPlaceLookup>(MockBehavior.Strict);

        var result = await new GetPlaceQueryHandler(places.Object).Handle(new GetPlaceQuery((decimal)lat, (decimal)lon), default);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(PunchCaptureMessages.PositionInvalid);
    }
}
