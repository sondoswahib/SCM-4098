using BookingService.Models;
using BookingService.Services;

namespace SCM4098.Tests;

public class BookingStoreTests
{
    [Fact]
    public void Add_AddsBookingSuccessfully()
    {
        var store = new BookingStore();
        var booking = new Booking
        {
            ResourceId = "4098-R1",
            CustomerName = "Test Customer",
            NumberOfTickets = 2
        };

        store.Add(booking);

        Assert.Equal(booking, store.GetById(booking.Id));
    }

    [Fact]
    public void GetAll_ReturnsAllBookings()
    {
        var store = new BookingStore();

        store.Add(new Booking { ResourceId = "4098-R1", CustomerName = "Customer 1", NumberOfTickets = 1 });
        store.Add(new Booking { ResourceId = "4098-R2", CustomerName = "Customer 2", NumberOfTickets = 2 });

        Assert.Equal(2, store.GetAll().Count());
    }

    [Fact]
    public void GetById_WithUnknownId_ReturnsNull()
    {
        var store = new BookingStore();

        var result = store.GetById(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public void Update_UpdatesExistingBooking()
    {
        var store = new BookingStore();
        var booking = new Booking
        {
            ResourceId = "4098-R1",
            CustomerName = "Old Name",
            NumberOfTickets = 1
        };

        store.Add(booking);
        booking.CustomerName = "New Name";

        var result = store.Update(booking);

        Assert.True(result);
        Assert.Equal("New Name", store.GetById(booking.Id)!.CustomerName);
    }

    [Fact]
    public void Update_WithUnknownBooking_ReturnsFalse()
    {
        var store = new BookingStore();
        var booking = new Booking { CustomerName = "Unknown" };

        Assert.False(store.Update(booking));
    }

    [Fact]
    public void Delete_RemovesExistingBooking()
    {
        var store = new BookingStore();
        var booking = new Booking { CustomerName = "Test" };
        store.Add(booking);

        var result = store.Delete(booking.Id);

        Assert.True(result);
        Assert.Null(store.GetById(booking.Id));
    }

    [Fact]
    public void Delete_WithUnknownId_ReturnsFalse()
    {
        var store = new BookingStore();

        Assert.False(store.Delete(Guid.NewGuid()));
    }
}