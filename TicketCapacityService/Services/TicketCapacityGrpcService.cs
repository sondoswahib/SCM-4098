using Grpc.Core;
using TicketCapacityService;

namespace TicketCapacityService.Services;

public class TicketCapacityGrpcService : TicketCapacity.TicketCapacityBase
{
    private readonly CapacityManager _capacityManager;

    public TicketCapacityGrpcService(CapacityManager capacityManager)
    {
        _capacityManager = capacityManager;
    }

    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    {
        var resource = _capacityManager.GetAvailability(request.ResourceId);

        if (resource == null)
        {
            return Task.FromResult(new AvailabilityResponse
            {
                Success = false,
                Message = "Resource not found."
            });
        }

        return Task.FromResult(new AvailabilityResponse
        {
            ResourceId = resource.ResourceId,
            InitialCapacity = resource.InitialCapacity,
            AvailableCapacity = resource.AvailableCapacity,
            Success = true,
            Message = "Availability retrieved successfully."
        });
    }

    public override Task<TicketResponse> ReserveTickets(
        TicketRequest request,
        ServerCallContext context)
    {
        var success = _capacityManager.ReserveTickets(
            request.ResourceId,
            request.Quantity);

        var resource = _capacityManager.GetAvailability(request.ResourceId);

        return Task.FromResult(new TicketResponse
        {
            Success = success,
            Message = success ? "Tickets reserved successfully." : "Reservation rejected.",
            RemainingCapacity = resource?.AvailableCapacity ?? 0
        });
    }

    public override Task<TicketResponse> ReleaseTickets(
        TicketRequest request,
        ServerCallContext context)
    {
        var success = _capacityManager.ReleaseTickets(
            request.ResourceId,
            request.Quantity);

        var resource = _capacityManager.GetAvailability(request.ResourceId);

        return Task.FromResult(new TicketResponse
        {
            Success = success,
            Message = success ? "Tickets released successfully." : "Release rejected.",
            RemainingCapacity = resource?.AvailableCapacity ?? 0
        });
    }
}
