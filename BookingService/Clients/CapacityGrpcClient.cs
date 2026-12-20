using Grpc.Net.Client;
using BookingService.Grpc;

namespace BookingService.Clients;

public class CapacityGrpcClient : ICapacityGrpcClient
{
    private readonly TicketCapacity.TicketCapacityClient _client;

    public CapacityGrpcClient(string address)
    {
        var channel = GrpcChannel.ForAddress(address);
        _client = new TicketCapacity.TicketCapacityClient(channel);
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(string resourceId)
    {
        return await _client.GetAvailabilityAsync(
            new AvailabilityRequest
            {
                ResourceId = resourceId
            });
    }

    public async Task<TicketResponse> ReserveTicketsAsync(
        string resourceId,
        int quantity,
        string reservationId)
    {
        return await _client.ReserveTicketsAsync(
            new TicketRequest
            {
                ResourceId = resourceId,
                Quantity = quantity,
                ReservationId = reservationId
            });
    }

    public async Task<TicketResponse> ReleaseTicketsAsync(
        string resourceId,
        int quantity,
        string reservationId)
    {
        return await _client.ReleaseTicketsAsync(
            new TicketRequest
            {
                ResourceId = resourceId,
                Quantity = quantity,
                ReservationId = reservationId
            });
    }
}