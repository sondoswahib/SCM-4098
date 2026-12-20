using Xunit;
using Moq;
using CoreWCF;
using BookingService.Soap;
using BookingService.Clients;
using BookingService.Grpc;

namespace SCM4098.Tests;

public class SoapServiceTests
{
    private readonly Mock<ICapacityGrpcClient> _mockClient;
    private readonly AvailabilitySoapService _service;

    public SoapServiceTests()
    {
        _mockClient = new Mock<ICapacityGrpcClient>();
        _service = new AvailabilitySoapService(_mockClient.Object);
    }

    [Fact]
    public async Task GetAvailability_ValidResource_ReturnsAvailability()
    {
        _mockClient
            .Setup(x => x.GetAvailabilityAsync("4098-R1"))
            .ReturnsAsync(new AvailabilityResponse
            {
                Success = true,
                ResourceId = "4098-R1",
                InitialCapacity = 4118,
                AvailableCapacity = 4118
            });

        var result = await _service.GetAvailability("4098-R1");

        Assert.Equal("4098-R1", result.ResourceId);
        Assert.Equal(4118, result.InitialCapacity);
        Assert.Equal(4118, result.AvailableCapacity);
    }

    [Fact]
    public async Task GetAvailability_EmptyResourceId_ThrowsFault()
    {
        await Assert.ThrowsAsync<FaultException>(
            () => _service.GetAvailability(""));
    }

    [Fact]
    public async Task GetAvailability_InvalidResource_ThrowsFault()
    {
        _mockClient
            .Setup(x => x.GetAvailabilityAsync("INVALID"))
            .ReturnsAsync(new AvailabilityResponse
            {
                Success = false
            });

        await Assert.ThrowsAsync<FaultException>(
            () => _service.GetAvailability("INVALID"));
    }
}