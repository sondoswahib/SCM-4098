using TicketCapacityService.Models;

namespace TicketCapacityService.Services;

public class CapacityManager
{
    private readonly Dictionary<string, TicketResource> _resources = new();

    private readonly Dictionary<string, (string ResourceId, int Quantity)>
        _reservations = new();

    private readonly object _lock = new();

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
        lock (_lock)
        {
            _resources.TryGetValue(resourceId, out var resource);
            return resource;
        }
    }

    public bool ReserveTickets(
        string resourceId,
        int quantity,
        string reservationId)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(reservationId) || quantity <= 0)
                return false;

            if (!_resources.TryGetValue(resourceId, out var resource))
                return false;

            if (resource.AvailableCapacity < quantity)
                return false;

            if (_reservations.TryGetValue(reservationId, out var existing))
            {
                if (existing.ResourceId != resourceId)
                    return false;

                _reservations[reservationId] =
                    (resourceId, existing.Quantity + quantity);
            }
            else
            {
                _reservations[reservationId] = (resourceId, quantity);
            }

            resource.AvailableCapacity -= quantity;
            return true;
        }
    }

    public bool ReleaseTickets(
        string resourceId,
        int quantity,
        string reservationId)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(reservationId) || quantity <= 0)
                return false;

            if (!_resources.TryGetValue(resourceId, out var resource))
                return false;

            if (!_reservations.TryGetValue(reservationId, out var reservation))
                return false;

            if (reservation.ResourceId != resourceId ||
                quantity > reservation.Quantity)
                return false;

            resource.AvailableCapacity += quantity;

            int remainingReserved = reservation.Quantity - quantity;

            if (remainingReserved == 0)
                _reservations.Remove(reservationId);
            else
                _reservations[reservationId] =
                    (resourceId, remainingReserved);

            return true;
        }
    }
}