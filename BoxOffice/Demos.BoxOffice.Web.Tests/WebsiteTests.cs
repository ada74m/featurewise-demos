using System.Net;
using AngleSharp.Dom;
using Demos.Web.Testing;

namespace Demos.BoxOffice.Web.Tests;

// The website over HTTP, as a browser reaches it, with no scripts running: every page has to work without them.
public sealed class WebsiteTests : IDisposable
{
    private const string Performances = "/box-office/performances";
    private const string YourTickets = "/box-office/your-tickets";

    private readonly Visitor<Program> _visitor = new();

    public void Dispose() => _visitor.Dispose();

    [Fact]
    public async Task EachPerformanceOffersOnlyWhatTheCallerCanDoNow()
    {
        await _visitor.Become("Theatregoer", Performances);
        Assert.Equal(["Buy seats"], ButtonsFor("friday"));
        Assert.Equal(["Join the returns queue"], ButtonsFor("saturday-matinee"));

        await _visitor.Press("Box office staff");
        Assert.Equal(["Join the returns queue", "Release the house seats", "Cancel it"], ButtonsFor("saturday-matinee"));
    }

    [Fact]
    public async Task APerformanceWithNoSeatsToBuySaysWhy()
    {
        await _visitor.Become("Theatregoer", Performances);
        Assert.StartsWith("I'm sorry, it's sold out.", ReasonFor("saturday-matinee"));

        await _visitor.Press("Join the returns queue");
        await _visitor.Open(Performances);
        Assert.Equal("It's sold out, and you're in the returns queue.", ReasonFor("saturday-matinee"));
        Assert.Equal(YourTickets, _visitor.Page.QuerySelector("#saturday-matinee a")!.GetAttribute("href"));
        Assert.Empty(ButtonsFor("saturday-matinee"));

        await _visitor.Press("Box office staff");
        await Press("friday", "Cancel it");
        await _visitor.Press("Theatregoer");
        await _visitor.Open(Performances);
        Assert.Equal("I'm sorry, it's been cancelled.", ReasonFor("friday"));
    }

    [Fact]
    public async Task ATheatregoerBuysTheSeatsThatAreLeft()
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("friday", "Buy seats");
        Assert.Equal("Buy seats", _visitor.Heading);

        await _visitor.Press("Buy them", ("Seats", "4"));
        Assert.Equal("Not enough seats", _visitor.Heading);

        await _visitor.Press("Buy 2 seats");
        Assert.StartsWith("Bought: 2 seats.", _visitor.Notice);
        Assert.Equal(YourTickets, _visitor.Address);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    public async Task AFormWithoutANumberOfSeatsAsksForOne(string seats)
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("friday", "Buy seats");

        await _visitor.Press("Buy them", ("Seats", seats));

        Assert.Equal(HttpStatusCode.OK, _visitor.Response.StatusCode);
        Assert.Equal("Seats", _visitor.Page.QuerySelector(".missing input")!.GetAttribute("name"));
    }

    [Fact]
    public async Task SeatsThatArentANumberAreRefused()
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("friday", "Buy seats");

        await _visitor.Press("Buy them", ("Seats", "two"));

        Assert.Equal(HttpStatusCode.BadRequest, _visitor.Response.StatusCode);
    }

    [Fact]
    public async Task HouseSeatsReachWhoeverIsWaitingForReturns()
    {
        await _visitor.Become("Theatregoer", Performances);
        await _visitor.Press("Join the returns queue");
        Assert.Equal("You're in the returns queue.", _visitor.Notice);
        Assert.Null(_visitor.FormOf("Buy seats"));

        await _visitor.Press("Box office staff");
        await _visitor.Open(Performances);
        await _visitor.Press("Release the house seats");
        Assert.EndsWith("has 4 seats left.", _visitor.Notice);

        await _visitor.Press("Theatregoer");
        await _visitor.Open(YourTickets);
        Assert.NotNull(_visitor.FormOf("Buy seats"));
    }

    [Fact]
    public async Task OnlyStaffMayCancelAPerformance()
    {
        await _visitor.Become("Theatregoer", Performances);
        var (_, values) = Visitor<Program>.Fill(_visitor.FormOf("Join the returns queue")!);

        await _visitor.Post("/box-office/CancelPerformance", values);

        Assert.Equal(HttpStatusCode.Forbidden, _visitor.Response.StatusCode);
    }

    [Fact]
    public async Task CancellingAsksFirst()
    {
        await _visitor.Become("Box office staff", Performances);

        var form = ButtonFor("friday", "Cancel it").Closest("form")!;

        Assert.StartsWith("Cancel Friday", form.GetAttribute("hx-confirm"));
        Assert.Null(ButtonFor("friday", "Buy seats").Closest("form")!.GetAttribute("hx-confirm"));
    }

    [Fact]
    public async Task AFormSentTwiceAtOnceBuysOnce()
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("thursday", "Buy seats");
        var (address, values) = Visitor<Program>.Fill(_visitor.FormOf("Buy them")!, ("Seats", "3"));

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _visitor.Client.PostAsync(address, new FormUrlEncodedContent(values))));

        await _visitor.Open(YourTickets);
        Assert.Equal(["2", "3"], SeatsBought());
    }

    [Fact]
    public async Task AFormSentAgainGetsTheSameAnswer()
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("thursday", "Buy seats");
        var (address, values) = Visitor<Program>.Fill(_visitor.FormOf("Buy them")!, ("Seats", "3"));

        await _visitor.Post(address, values);
        var first = _visitor.Notice;
        await _visitor.Post(address, values);

        Assert.StartsWith("Bought: 3 seats.", first);
        Assert.Equal(first, _visitor.Notice);
    }

    [Fact]
    public async Task AFormSentAgainWithSomethingChangedIsAnotherRequest()
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("thursday", "Buy seats");
        var form = _visitor.FormOf("Buy them")!;

        foreach (var seats in new[] { "3", "4" })
        {
            var (address, values) = Visitor<Program>.Fill(form, ("Seats", seats));
            await _visitor.Post(address, values);
        }

        Assert.Equal(["2", "3", "4"], SeatsBought());
    }

    [Fact]
    public async Task HtmxAnsweringInPlaceIsToldToChangeTheWholePageWhenAResultLeadsOn()
    {
        await _visitor.Become("Theatregoer", Performances);
        await Press("thursday", "Buy seats");
        _visitor.Client.DefaultRequestHeaders.Add("HX-Target", "thursday");

        await _visitor.Press("Buy them", ("Seats", "1"));

        Assert.Equal(HttpStatusCode.OK, _visitor.Response.StatusCode);
        Assert.Equal([YourTickets], _visitor.Response.Headers.GetValues("HX-Location"));
    }

    private Task Press(string performance, string button)
    {
        var (address, values) = Visitor<Program>.Fill(ButtonFor(performance, button).Closest("form")!);
        return _visitor.Post(address, values);
    }

    private IElement ButtonFor(string performance, string button) =>
        _visitor.Page.QuerySelectorAll($"#{performance} button").Single(element => element.TextContent == button);

    private IEnumerable<string> ButtonsFor(string performance) =>
        _visitor.Page.QuerySelectorAll($"#{performance} button").Select(element => element.TextContent);

    private string ReasonFor(string performance) =>
        _visitor.Page.QuerySelector($"#{performance} p")!.TextContent;

    private IEnumerable<string> SeatsBought() =>
        _visitor.Page.QuerySelectorAll("tbody tr td:nth-child(2)").Select(cell => cell.TextContent).Order();
}
