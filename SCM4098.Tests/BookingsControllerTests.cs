using BookingService.Clients;
using BookingService.Controllers;
using BookingService.Services;
using BookingService.WebSockets;
using Microsoft.AspNetCore.Mvc;
using Moq;
using BookingService.Grpc;
using BookingService.Models;
namespace SCM4098.Tests;

public class BookingsControllerTests
{
    private readonly Mock<ICapacityGrpcClient> _mockCapacityClient;
    private readonly BookingStore _bookingStore;
    private readonly WebSocketConnectionManager _webSocketManager;
    private readonly BookingsController _controller;

    public BookingsControllerTests()
    {
        _mockCapacityClient = new Mock<ICapacityGrpcClient>();
        _bookingStore = new BookingStore();
        _webSocketManager = new WebSocketConnectionManager();

        _controller = new BookingsController(
            _mockCapacityClient.Object,
            _bookingStore,
            _webSocketManager
        );
    }

    [Fact]
    public async Task CreateBooking_WithEmptyResourceId_ReturnsBadRequest()
    {
        var request = new CreateBookingRequest
        {
            ResourceId = "",
            CustomerName = "Test Customer",
            NumberOfTickets = 2
        };

        var result = await _controller.CreateBooking(request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateBooking_WithEmptyCustomerName_ReturnsBadRequest()
    {
        var request = new CreateBookingRequest
        {
            ResourceId = "4098-R1",
            CustomerName = "",
            NumberOfTickets = 2
        };

        var result = await _controller.CreateBooking(request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4)]
    public async Task CreateBooking_WithInvalidTicketQuantity_ReturnsBadRequest(int quantity)
    {
        var request = new CreateBookingRequest
        {
            ResourceId = "4098-R1",
            CustomerName = "Test Customer",
            NumberOfTickets = quantity
        };

        var result = await _controller.CreateBooking(request);

        Assert.IsType<BadRequestObjectResult>(result);
    }
    [Fact]
public async Task CreateBooking_WithValidRequest_ReturnsCreated()
{
    var request = new CreateBookingRequest
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 2
    };

    _mockCapacityClient
        .Setup(x => x.ReserveTicketsAsync(
            "4098-R1", 2, It.IsAny<string>()))
        .ReturnsAsync(new TicketResponse
        {
            Success = true,
            Message = "Reservation successful",
            RemainingCapacity = 4116
        });

    var result = await _controller.CreateBooking(request);

    var createdResult = Assert.IsType<CreatedAtActionResult>(result);
    Assert.NotNull(createdResult.Value);

    Assert.Single(_bookingStore.GetAll());

    var booking = _bookingStore.GetAll().First();

    Assert.Equal("4098-R1", booking.ResourceId);
    Assert.Equal("Test Customer", booking.CustomerName);
    Assert.Equal(2, booking.NumberOfTickets);

    _mockCapacityClient.Verify(
        x => x.ReserveTicketsAsync(
            "4098-R1", 2, It.IsAny<string>()),
        Times.Once);
}
[Fact]
public async Task CreateBooking_WhenCapacityIsInsufficient_ReturnsConflict()
{
    var request = new CreateBookingRequest
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 2
    };

    _mockCapacityClient
        .Setup(x => x.ReserveTicketsAsync(
            "4098-R1", 2, It.IsAny<string>()))
        .ReturnsAsync(new TicketResponse
        {
            Success = false,
            Message = "Insufficient capacity",
            RemainingCapacity = 1
        });

    var result = await _controller.CreateBooking(request);

    Assert.IsType<ConflictObjectResult>(result);

    Assert.Empty(_bookingStore.GetAll());

    _mockCapacityClient.Verify(
        x => x.ReserveTicketsAsync(
            "4098-R1", 2, It.IsAny<string>()),
        Times.Once);
}
[Fact]
public async Task CreateBooking_WhenGrpcIsUnavailable_Returns503()
{
    var request = new CreateBookingRequest
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 2
    };

    _mockCapacityClient
        .Setup(x => x.ReserveTicketsAsync(
            "4098-R1", 2, It.IsAny<string>()))
        .ThrowsAsync(new Grpc.Core.RpcException(
            new Grpc.Core.Status(
                Grpc.Core.StatusCode.Unavailable,
                "Service unavailable")));

    var result = await _controller.CreateBooking(request);

    var statusResult = Assert.IsType<ObjectResult>(result);
    Assert.Equal(503, statusResult.StatusCode);

    Assert.Empty(_bookingStore.GetAll());
}
[Fact]
public async Task UpdateBooking_WithValidRequest_ReturnsOk()
{
    var booking = new Booking
    {
        ResourceId = "4098-R1",
        CustomerName = "Old Customer",
        NumberOfTickets = 2
    };

    _bookingStore.Add(booking);

    _mockCapacityClient
        .Setup(x => x.ReserveTicketsAsync(
            "4098-R1", 1, booking.Id.ToString()))
        .ReturnsAsync(new TicketResponse
        {
            Success = true,
            RemainingCapacity = 4115
        });

    _mockCapacityClient
        .Setup(x => x.GetAvailabilityAsync("4098-R1"))
        .ReturnsAsync(new AvailabilityResponse
        {
            Success = true,
            ResourceId = "4098-R1",
            InitialCapacity = 4118,
            AvailableCapacity = 4115
        });

    var request = new CreateBookingRequest
    {
        ResourceId = "4098-R1",
        CustomerName = "Updated Customer",
        NumberOfTickets = 3
    };

    var result = await _controller.UpdateBooking(booking.Id, request);

    Assert.IsType<OkObjectResult>(result);

    var updatedBooking = _bookingStore.GetById(booking.Id)!;

    Assert.Equal("Updated Customer", updatedBooking.CustomerName);
    Assert.Equal(3, updatedBooking.NumberOfTickets);

    _mockCapacityClient.Verify(
        x => x.ReserveTicketsAsync(
            "4098-R1", 1, booking.Id.ToString()),
        Times.Once);
}
[Fact]
public async Task UpdateBooking_WhenCapacityIsInsufficient_ReturnsConflict()
{
    var booking = new Booking
    {
        ResourceId = "4098-R1",
        CustomerName = "Old Customer",
        NumberOfTickets = 2
    };

    _bookingStore.Add(booking);

    _mockCapacityClient
        .Setup(x => x.ReserveTicketsAsync(
            "4098-R1", 1, booking.Id.ToString()))
        .ReturnsAsync(new TicketResponse
        {
            Success = false,
            Message = "Insufficient capacity"
        });

    var request = new CreateBookingRequest
    {
        ResourceId = "4098-R1",
        CustomerName = "New Customer",
        NumberOfTickets = 3
    };

    var result = await _controller.UpdateBooking(booking.Id, request);

    Assert.IsType<ConflictObjectResult>(result);

    var unchangedBooking = _bookingStore.GetById(booking.Id)!;

    Assert.Equal("Old Customer", unchangedBooking.CustomerName);
    Assert.Equal(2, unchangedBooking.NumberOfTickets);
}
[Fact]
public async Task UpdateBooking_WhenTicketQuantityDecreases_ReleasesCapacity()
{
    var booking = new Booking
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 3
    };

    _bookingStore.Add(booking);

    _mockCapacityClient
        .Setup(x => x.ReleaseTicketsAsync(
            "4098-R1", 1, booking.Id.ToString()))
        .ReturnsAsync(new TicketResponse
        {
            Success = true,
            RemainingCapacity = 4116
        });

    _mockCapacityClient
        .Setup(x => x.GetAvailabilityAsync("4098-R1"))
        .ReturnsAsync(new AvailabilityResponse
        {
            Success = true,
            ResourceId = "4098-R1",
            InitialCapacity = 4118,
            AvailableCapacity = 4116
        });

    var request = new CreateBookingRequest
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 2
    };

    var result = await _controller.UpdateBooking(booking.Id, request);

    Assert.IsType<OkObjectResult>(result);

    Assert.Equal(
        2,
        _bookingStore.GetById(booking.Id)!.NumberOfTickets);

    _mockCapacityClient.Verify(
        x => x.ReleaseTicketsAsync(
            "4098-R1", 1, booking.Id.ToString()),
        Times.Once);
}
[Fact]
public async Task DeleteBooking_WithActiveBooking_ReleasesTicketsAndDeletesBooking()
{
    var booking = new Booking
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 2
    };

    _bookingStore.Add(booking);

    _mockCapacityClient
        .Setup(x => x.ReleaseTicketsAsync(
            "4098-R1", 2, booking.Id.ToString()))
        .ReturnsAsync(new TicketResponse
        {
            Success = true,
            RemainingCapacity = 4118
        });

    _mockCapacityClient
        .Setup(x => x.GetAvailabilityAsync("4098-R1"))
        .ReturnsAsync(new AvailabilityResponse
        {
            Success = true,
            ResourceId = "4098-R1",
            InitialCapacity = 4118,
            AvailableCapacity = 4118
        });

    var result = await _controller.DeleteBooking(booking.Id);

    Assert.IsType<OkObjectResult>(result);
    Assert.Null(_bookingStore.GetById(booking.Id));

    _mockCapacityClient.Verify(
        x => x.ReleaseTicketsAsync(
            "4098-R1", 2, booking.Id.ToString()),
        Times.Once);
}
[Fact]
public async Task DeleteBooking_WhenReleaseFails_ReturnsConflictAndKeepsBooking()
{
    var booking = new Booking
    {
        ResourceId = "4098-R1",
        CustomerName = "Test Customer",
        NumberOfTickets = 2
    };

    _bookingStore.Add(booking);

    _mockCapacityClient
        .Setup(x => x.ReleaseTicketsAsync(
            "4098-R1", 2, booking.Id.ToString()))
        .ReturnsAsync(new TicketResponse
        {
            Success = false,
            Message = "Release failed"
        });

    var result = await _controller.DeleteBooking(booking.Id);

    Assert.IsType<ConflictObjectResult>(result);

    var existingBooking = _bookingStore.GetById(booking.Id);

    Assert.NotNull(existingBooking);
    Assert.Equal(2, existingBooking.NumberOfTickets);
}
}