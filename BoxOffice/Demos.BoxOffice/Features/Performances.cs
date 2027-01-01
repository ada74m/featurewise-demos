using Featurewise;

namespace Demos.BoxOffice;

// Every performance of the production, in order, each with only the links that would work for this caller
// now. Where there's no link to buy seats, it says why, and what the caller can do instead. Cancelling and
// releasing house seats are offered to staff alone, and nobody else hears of them.
public class Performances(IPerformances performances, IReturnsQueue queue, LinkPermissions permissions, Invocation invocation)
    : Query<Performances.Args, Performances.Result>
{
    public record Args : Link<Performances, Result>;

    public record Result(IReadOnlyList<Entry> Performances, YourTickets.Args LinkToYourTickets);

    public record Entry(
        Performance Performance,
        Buying Buying,
        CancelPerformance.Args? LinkToCancel,
        ReleaseHouseSeats.Args? LinkToReleaseHouseSeats);

    // A link to buy seats, or the reason there isn't one.
    public abstract record Buying
    {
        private Buying()
        {
        }

        public record Available(BuySeats.Args LinkToBuySeats) : Buying;

        public record SoldOut(JoinReturnsQueue.Args LinkToJoinReturnsQueue) : Buying;

        // Sold out, and the caller is already waiting for returns.
        public record InReturnsQueue(YourTickets.Args LinkToYourTickets) : Buying;

        public record Cancelled : Buying;
    }

    public override async Task<Result> Invoke(Args args, CancellationToken cancellationToken)
    {
        var caller = invocation.Caller.Identity?.Name;
        var waiting = (await queue.All(cancellationToken))
            .Where(place => place.Theatregoer == caller)
            .Select(place => place.PerformanceId)
            .ToHashSet();

        var entries = new List<Entry>();
        foreach (var performance in await performances.All(cancellationToken))
        {
            var on = !performance.Cancelled;
            var cancel = new CancelPerformance.Args(performance.Id);
            var release = new ReleaseHouseSeats.Args(performance.Id);
            entries.Add(new Entry(
                performance,
                BuyingOf(performance, waiting.Contains(performance.Id)),
                on && await permissions.MayInvoke(cancel) ? cancel : null,
                on && performance.HouseSeats > 0 && await permissions.MayInvoke(release) ? release : null));
        }

        return new Result(entries, new YourTickets.Args());
    }

    private static Buying BuyingOf(Performance performance, bool waiting)
    {
        if (performance.Cancelled)
            return new Buying.Cancelled();
        if (performance.SeatsLeft > 0)
            return new Buying.Available(new BuySeats.Args(performance.Id, null));
        if (waiting)
            return new Buying.InReturnsQueue(new YourTickets.Args());
        return new Buying.SoldOut(new JoinReturnsQueue.Args(performance.Id));
    }
}
