using CoreWCF;
using BookingService.Clients;

namespace BookingService.Soap;

[ServiceContract]
public interface IAvailabilitySoapService
{
    [OperationContract]
    Task<AvailabilitySoapResponse> GetAvailability(string resourceId);
}

public class AvailabilitySoapResponse
{
    public string ResourceId { get; set; } = string.Empty;
    public int InitialCapacity { get; set; }
    public int AvailableCapacity { get; set; }
}

public class AvailabilitySoapService : IAvailabilitySoapService
{
    private readonly ICapacityGrpcClient _capacityClient;

    public AvailabilitySoapService(ICapacityGrpcClient capacityClient)
    {
        _capacityClient = capacityClient;
    }

    public async Task<AvailabilitySoapResponse> GetAvailability(string resourceId)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
        {
            throw new FaultException("Resource ID is required.");
        }

        var result = await _capacityClient.GetAvailabilityAsync(resourceId);

        if (!result.Success)
        {
            throw new FaultException("Invalid resource ID.");
        }

        return new AvailabilitySoapResponse
        {
            ResourceId = result.ResourceId,
            InitialCapacity = result.InitialCapacity,
            AvailableCapacity = result.AvailableCapacity
        };
    }
}