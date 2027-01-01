using Demos.Web;

namespace Demos.BoxOffice.Web;

// The box office's results that need no page of their own, and what follows each.
public static class WaysOn
{
    public static WayOn? After(object result) => result switch
    {
        BuySeats.Result.Bought done => new($"Bought: {Seats.Count(done.Booking.Seats)}. Your reference is {done.Booking.Reference}.", done.LinkToYourTickets),
        BuySeats.Result.PerformanceCancelled no => new("That performance has been cancelled. These are the others.", no.LinkToOtherPerformances),
        JoinReturnsQueue.Result.Joined done => new("You're in the returns queue.", done.LinkToYourTickets),
        JoinReturnsQueue.Result.AlreadyQueuing no => new("You were in the returns queue already.", no.LinkToYourTickets),
        JoinReturnsQueue.Result.PerformanceCancelled no => new("That performance has been cancelled. These are the others.", no.LinkToOtherPerformances),
        CancelPerformance.Result.Cancelled done => new($"Cancelled: {done.Performance.When}.", done.LinkToPerformances),
        ReleaseHouseSeats.Result.Released done => new($"The house seats are on sale: {done.Performance.When} has {Seats.Count(done.Performance.SeatsLeft)} left.", done.LinkToPerformances),
        ResetDemo.Result => new("The demo has started again.", new Performances.Args()),
        _ => null
    };
}
