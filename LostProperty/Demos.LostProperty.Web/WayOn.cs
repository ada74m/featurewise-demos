using Featurewise;

namespace Demos.LostProperty.Web;

// A result that needs no page of its own: what to say, and where to go next, by a link the result offers.
public record WayOn(string Message, Link Next)
{
    public static WayOn? After(object result) => result switch
    {
        HandInItem.Result.HandedIn done => new($"Handed in: {done.Item.Description}.", done.LinkToUnclaimedItems),
        ReportLostItem.Result.Reported done => new($"Reported. Your reference is {done.Report.Reference}.", done.LinkToYourReports),
        ClaimItem.Result.Claimed done => new($"Claimed: {done.Item.Description}. Collect it from {done.Item.Station}.", done.LinkToYourReports),
        ResetDemo.Result => new("The demo has started again.", new UnclaimedItems.Args()),
        _ => null
    };
}
