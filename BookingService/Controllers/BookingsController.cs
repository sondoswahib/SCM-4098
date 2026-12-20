
using BookingService.Clients;
using BookingService.Models;
using BookingService.Services;
using BookingService.WebSockets;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BookingService.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly ICapacityGrpcClient _capacityClient;
    private readonly BookingStore _bookingStore;
    private readonly WebSocketConnectionManager _webSocketManager;

    public BookingsController(
        ICapacityGrpcClient capacityClient,
        BookingStore bookingStore,
        WebSocketConnectionManager webSocketManager)
    {
        _capacityClient = capacityClient;
        _bookingStore = bookingStore;
        _webSocketManager = webSocketManager;
    }

    [HttpGet("availability/{resourceId}")]
    public async Task<IActionResult> GetAvailability(string resourceId)
    {
        try
        {
            var result = await _capacityClient.GetAvailabilityAsync(resourceId);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(new
            {
                resourceId = result.ResourceId,
                initialCapacity = result.InitialCapacity,
                availableCapacity = result.AvailableCapacity
            });
        }
        catch (RpcException)
        {
            return StatusCode(503, new
            {
                message = "Ticket capacity service is unavailable."
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateBooking(CreateBookingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ResourceId) ||
            string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return BadRequest(new
            {
                message = "Resource ID and customer name are required."
            });
        }

        if (request.NumberOfTickets < 1 || request.NumberOfTickets > 3)
        {
            return BadRequest(new
            {
                message = "A booking must contain between 1 and 3 tickets."
            });
        }

        var booking = new Booking
        {
            ResourceId = request.ResourceId,
            CustomerName = request.CustomerName,
            NumberOfTickets = request.NumberOfTickets
        };

        try
        {
            var result = await _capacityClient.ReserveTicketsAsync(
                booking.ResourceId,
                booking.NumberOfTickets,
                booking.Id.ToString());

            if (!result.Success)
                return Conflict(new { message = result.Message });

            _bookingStore.Add(booking);

            await NotifySubscribersAsync(
                booking.Id,
                booking.ResourceId,
                "BookingCreated");

            return CreatedAtAction(
                nameof(GetBooking),
                new { id = booking.Id },
                booking);
        }
        catch (RpcException)
        {
            return StatusCode(503, new
            {
                message = "Ticket capacity service is unavailable. Booking was not created."
            });
        }
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetBooking(Guid id)
    {
        var booking = _bookingStore.GetById(id);

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        return Ok(booking);
    }

    [HttpGet]
    public IActionResult GetAllBookings()
    {
        return Ok(_bookingStore.GetAll());
    }
     [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateBooking(
        Guid id,
        CreateBookingRequest request)
    {
        var booking = _bookingStore.GetById(id);

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        if (string.IsNullOrWhiteSpace(request.CustomerName))
            return BadRequest(new { message = "Customer name is required." });

        if (request.NumberOfTickets < 1 || request.NumberOfTickets > 3)
            return BadRequest(new { message = "A booking must contain between 1 and 3 tickets." });

        if (request.ResourceId != booking.ResourceId)
            return BadRequest(new { message = "Changing the resource is not allowed." });

        try
        {
            int difference = request.NumberOfTickets - booking.NumberOfTickets;

            if (difference > 0)
            {
                var reserveResult = await _capacityClient.ReserveTicketsAsync(
                    booking.ResourceId,
                    difference,
                    booking.Id.ToString());

                if (!reserveResult.Success)
                    return Conflict(new { message = reserveResult.Message });
            }
            else if (difference < 0)
            {
                var releaseResult = await _capacityClient.ReleaseTicketsAsync(
                    booking.ResourceId,
                    -difference,
                    booking.Id.ToString());

                if (!releaseResult.Success)
                    return Conflict(new { message = releaseResult.Message });
            }

            booking.CustomerName = request.CustomerName;
            booking.NumberOfTickets = request.NumberOfTickets;

            _bookingStore.Update(booking);

            await NotifySubscribersAsync(
                booking.Id,
                booking.ResourceId,
                "BookingUpdated");

            return Ok(booking);
        }
        catch (RpcException)
        {
            return StatusCode(503, new
            {
                message = "Ticket capacity service is unavailable."
            });
        }
    }
[Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteBooking(Guid id)
    {
        var booking = _bookingStore.GetById(id);

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        try
        {
            if (booking.Status == BookingStatus.Active)
            {
                var result = await _capacityClient.ReleaseTicketsAsync(
                    booking.ResourceId,
                    booking.NumberOfTickets,
                    booking.Id.ToString());

                if (!result.Success)
                    return Conflict(new { message = result.Message });
            }

            _bookingStore.Delete(id);

            await NotifySubscribersAsync(
                booking.Id,
                booking.ResourceId,
                "BookingCancelled");

            return Ok(new
            {
                message = "Booking deleted successfully."
            });
        }
        catch (RpcException)
        {
            return StatusCode(503, new
            {
                message = "Ticket capacity service is unavailable."
            });
        }
    }

    private async Task NotifySubscribersAsync(
        Guid transactionId,
        string resourceId,
        string eventType)
    {
        try
        {
            var availability =
                await _capacityClient.GetAvailabilityAsync(resourceId);

            if (!availability.Success)
                return;

            await _webSocketManager.BroadcastAsync(resourceId, new
            {
                transactionId,
                resourceId,
                eventType,
                remainingCapacity = availability.AvailableCapacity
            });
        }
        catch (Exception)
        {
            // Notification failure must not undo a successful booking operation.
        }
    }
}

public class CreateBookingRequest
{
    public string ResourceId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int NumberOfTickets { get; set; }
}
