using BookingService.Models;
using System.Collections.Concurrent;

namespace BookingService.Services;

public class BookingStore
{
    private readonly ConcurrentDictionary<Guid, Booking> _bookings = new();

    public IEnumerable<Booking> GetAll()
    {
        return _bookings.Values;
    }

    public Booking? GetById(Guid id)
    {
        _bookings.TryGetValue(id, out var booking);
        return booking;
    }

    public void Add(Booking booking)
    {
        _bookings[booking.Id] = booking;
    }

    public bool Update(Booking booking)
    {
        if (!_bookings.ContainsKey(booking.Id))
            return false;

        _bookings[booking.Id] = booking;
        return true;
    }

    public bool Delete(Guid id)
    {
        return _bookings.TryRemove(id, out _);
    }
}