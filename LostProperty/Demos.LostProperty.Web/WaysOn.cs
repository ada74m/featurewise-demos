using Demos.Web;

namespace Demos.LostProperty.Web;

// The office's results that need no page of their own, and what follows each.
public static class WaysOn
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
