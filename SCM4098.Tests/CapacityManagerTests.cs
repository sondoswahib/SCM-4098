using TicketCapacityService.Services;

namespace SCM4098.Tests;

public class CapacityManagerTests
{
    [Fact]
    public void GetAvailability_ReturnsInitialCapacity()
    {
        var manager = new CapacityManager();

        var result = manager.GetAvailability("4098-R1");

        Assert.NotNull(result);
        Assert.Equal(4118, result.AvailableCapacity);
        Assert.Equal(4118, result.InitialCapacity);
    }

    [Fact]
    public void ReserveTickets_WithValidQuantity_ReducesCapacity()
    {
        var manager = new CapacityManager();

        var result = manager.ReserveTickets("4098-R1", 2, "RES-1");

        Assert.True(result);
        Assert.Equal(4116, manager.GetAvailability("4098-R1")!.AvailableCapacity);
    }

    [Fact]
    public void ReserveTickets_WithInsufficientCapacity_ReturnsFalse()
    {
        var manager = new CapacityManager();

        var result = manager.ReserveTickets("4098-R1", 5000, "RES-1");

        Assert.False(result);
        Assert.Equal(4118, manager.GetAvailability("4098-R1")!.AvailableCapacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ReserveTickets_WithInvalidQuantity_ReturnsFalse(int quantity)
    {
        var manager = new CapacityManager();

        var result = manager.ReserveTickets("4098-R1", quantity, "RES-1");

        Assert.False(result);
        Assert.Equal(4118, manager.GetAvailability("4098-R1")!.AvailableCapacity);
    }

    [Fact]
    public void ReserveTickets_WithUnknownResource_ReturnsFalse()
    {
        var manager = new CapacityManager();

        var result = manager.ReserveTickets("INVALID", 1, "RES-1");

        Assert.False(result);
    }

    [Fact]
    public void ReleaseTickets_WithValidQuantity_IncreasesCapacity()
    {
        var manager = new CapacityManager();
        manager.ReserveTickets("4098-R1", 5, "RES-1");

        var result = manager.ReleaseTickets("4098-R1", 2, "RES-1");

        Assert.True(result);
        Assert.Equal(4115, manager.GetAvailability("4098-R1")!.AvailableCapacity);
    }

    [Fact]
    public void ReleaseTickets_WithoutReservation_ReturnsFalse()
    {
        var manager = new CapacityManager();

        var result = manager.ReleaseTickets("4098-R1", 1, "RES-1");

        Assert.False(result);
        Assert.Equal(4118, manager.GetAvailability("4098-R1")!.AvailableCapacity);
    }

    [Fact]
    public void ReleaseTickets_WithSameReservationTwice_ReturnsFalse()
    {
        var manager = new CapacityManager();

        manager.ReserveTickets("4098-R1", 2, "RES-1");

        var firstRelease = manager.ReleaseTickets("4098-R1", 2, "RES-1");
        var secondRelease = manager.ReleaseTickets("4098-R1", 2, "RES-1");

        Assert.True(firstRelease);
        Assert.False(secondRelease);
        Assert.Equal(4118, manager.GetAvailability("4098-R1")!.AvailableCapacity);
    }
}