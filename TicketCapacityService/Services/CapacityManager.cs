using TicketCapacityService.Models;

namespace TicketCapacityService.Services;

public class CapacityManager
{
    private readonly Dictionary<string, TicketResource> _resources = new();

    public CapacityManager()
    {
        AddResource("4098-R1", 4118);
        AddResource("4098-R2", 4123);
        AddResource("4098-R3", 4128);
    }

    private void AddResource(string id, int capacity)
    {
        _resources[id] = new TicketResource
        {
            ResourceId = id,
            InitialCapacity = capacity,
            AvailableCapacity = capacity
        };
    }

    public TicketResource? GetAvailability(string resourceId)
    {
        _resources.TryGetValue(resourceId, out var resource);
        return resource;
    }

    public bool ReserveTickets(string resourceId, int quantity)
    {
        if (quantity <= 0)
            return false;

        if (!_resources.TryGetValue(resourceId, out var resource))
            return false;

        if (resource.AvailableCapacity < quantity)
            return false;

        resource.AvailableCapacity -= quantity;
        return true;
    }

    public bool ReleaseTickets(string resourceId, int quantity)
    {
        if (quantity <= 0)
            return false;

        if (!_resources.TryGetValue(resourceId, out var resource))
            return false;

        if (resource.AvailableCapacity + quantity > resource.InitialCapacity)
            return false;

        resource.AvailableCapacity += quantity;
        return true;
    }
}
