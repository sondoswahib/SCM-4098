using BookingService.Grpc;

namespace BookingService.Clients;

public interface ICapacityGrpcClient
{
    Task<AvailabilityResponse> GetAvailabilityAsync(string resourceId);

    Task<TicketResponse> ReserveTicketsAsync(
        string resourceId,
        int quantity,
        string reservationId);

    Task<TicketResponse> ReleaseTicketsAsync(
        string resourceId,
        int quantity,
        string reservationId);
}