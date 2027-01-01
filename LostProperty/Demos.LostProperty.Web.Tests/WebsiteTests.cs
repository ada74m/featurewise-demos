using System.Net;
using Demos.Web.Testing;

namespace Demos.LostProperty.Web.Tests;

// The website over HTTP, as a browser reaches it, with no scripts running: every page has to work without them.
public sealed class WebsiteTests : IDisposable
{
    private readonly Visitor<Program> _visitor = new();

    public void Dispose() => _visitor.Dispose();

    [Fact]
    public async Task AVisitorChoosesWhoToBeAndReturnsToThePageTheyAskedFor()
    {
        await _visitor.Open("/lost-property/found-at/York");
        Assert.Equal(HttpStatusCode.Unauthorized, _visitor.Response.StatusCode);
        Assert.Equal("Who are you today?", _visitor.Heading);

        await _visitor.Press("Traveller");

        Assert.Equal(HttpStatusCode.OK, _visitor.Response.StatusCode);
        Assert.Equal("/lost-property/found-at/York", _visitor.Address);
        Assert.Contains("A tuba, in its case", _visitor.Main);
    }

    [Fact]
    public async Task ChoosingAPersonaNeverLeadsToAnotherWebsite()
    {
        await _visitor.Open("/lost-property/your-reports");

        await _visitor.Press("Traveller", ("returnTo", "https://example.com/"));

        Assert.Equal("/lost-property/unclaimed-items", _visitor.Address);
    }

    [Fact]
    public async Task OnlyAClerkIsOfferedAButtonToHandSomethingIn()
    {
        await _visitor.Become("Traveller");
        Assert.Null(_visitor.FormOf("Hand in an item"));

        await _visitor.Press("Clerk");
        Assert.NotNull(_visitor.FormOf("Hand in an item"));
    }

    [Fact]
    public async Task ACommandTheCallerMayNotInvokeIsForbidden()
    {
        await _visitor.Become("Traveller", "/lost-property/your-reports");
        var token = _visitor.FormOf("Report something lost")!.QuerySelector("[name=__RequestVerificationToken]")!.GetAttribute("value")!;

        await _visitor.Post("/lost-property/HandInItem", new() { ["__RequestVerificationToken"] = token });

        Assert.Equal(HttpStatusCode.Forbidden, _visitor.Response.StatusCode);
        Assert.Equal("You can't do that", _visitor.Heading);
    }

    [Fact]
    public async Task AFormAsksForWhatsMissingAndKeepsWhatWasFilledIn()
    {
        await _visitor.Become("Clerk");
        await _visitor.Press("Hand in an item");

        await _visitor.Press("Hand it in", ("Category", "Umbrella"));

        Assert.Equal("Umbrella", _visitor.Page.QuerySelector("[name=Category]")!.GetAttribute("value"));
        Assert.Equal(["Description", "Station"], _visitor.Page.QuerySelectorAll(".missing input").Select(input => input.GetAttribute("name")));
    }

    [Fact]
    public async Task ATravellerClaimsWhatAClerkHandedIn()
    {
        await _visitor.Become("Clerk");
        await _visitor.Press("Hand in an item");
        await _visitor.Press("Hand it in", ("Category", "Umbrella"), ("Description", "A black umbrella"), ("Station", "Crewe"));
        Assert.Equal("Handed in: A black umbrella.", _visitor.Notice);
        Assert.Equal("/lost-property/unclaimed-items", _visitor.Address);

        // The worker notices the match a moment after the item is handed in.
        await _visitor.Press("Traveller");
        await _visitor.Follow("Your lost reports");
        for (var attempt = 0; attempt < 50 && _visitor.FormOf("Claim it") is null; attempt++)
        {
            await Task.Delay(100);
            await _visitor.Open("/lost-property/your-reports");
        }
        await _visitor.Press("Claim it");

        Assert.Equal("Claimed: A black umbrella. Collect it from Crewe.", _visitor.Notice);
        Assert.Contains("You claimed it: A black umbrella.", _visitor.Main);
        Assert.Null(_visitor.FormOf("Claim it"));
    }

    [Fact]
    public async Task ANoticeIsShownOnce()
    {
        await _visitor.Become("Traveller");
        await _visitor.Press("Reset this demo");
        Assert.Equal("The demo has started again.", _visitor.Notice);

        await _visitor.Open(_visitor.Address);

        Assert.Null(_visitor.Notice);
    }

    [Fact]
    public async Task AReportOfSomethingTheOfficeHasOffersTheClaim()
    {
        await _visitor.Become("Traveller", "/lost-property/your-reports");
        await _visitor.Press("Report something lost");
        await _visitor.Press("Report it", ("Category", "Glove"), ("Description", "Red wool"));
        Assert.Equal("We may already have it", _visitor.Heading);

        await _visitor.Press("Claim it");

        Assert.Equal("Claimed: One left glove, red wool. Collect it from Crewe.", _visitor.Notice);
    }

    [Fact]
    public async Task AReferenceThatDoesntMatchOffersAnotherTryForTheSameItem()
    {
        await _visitor.Become("Traveller", "/lost-property/your-reports");
        await _visitor.Press("Report something lost");
        await _visitor.Press("Report it", ("Category", "Glove"), ("Description", "Red wool"));
        var reference = _visitor.FormOf("Claim it")!.QuerySelector("[name=Reference]")!.GetAttribute("value")!;

        await _visitor.Press("Claim it", ("Reference", "R-000001"));
        Assert.Equal("That reference doesn't match", _visitor.Heading);

        // The item goes along unseen, so only the reference is asked for.
        await _visitor.Press("Claim it", ("Reference", reference));
        Assert.StartsWith("Claimed: One left glove", _visitor.Notice);
    }

    [Fact]
    public async Task ACommandCantBeInvokedByFollowingAnAddress()
    {
        await _visitor.Become("Traveller");

        await _visitor.Open("/lost-property/ResetDemo");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, _visitor.Response.StatusCode);
        Assert.Equal("There's nothing here", _visitor.Heading);
    }

    [Fact]
    public async Task AWorkerHasNoAddress()
    {
        await _visitor.Become("Clerk");

        await _visitor.Open("/lost-property/HandleItemHandedIn");

        Assert.Equal(HttpStatusCode.NotFound, _visitor.Response.StatusCode);
    }

    [Fact]
    public async Task AFormWithoutItsAntiforgeryTokenIsRefused()
    {
        await _visitor.Become("Clerk");

        await _visitor.Post("/lost-property/ResetDemo", []);

        Assert.Equal(HttpStatusCode.BadRequest, _visitor.Response.StatusCode);
        Assert.Equal("That didn't make sense", _visitor.Heading);
    }

    [Fact]
    public async Task ArgumentsThatDontMakeALinkAreRefused()
    {
        await _visitor.Become("Clerk");

        await _visitor.Open("/lost-property/found-at/York?Station=Crewe");

        Assert.Equal(HttpStatusCode.BadRequest, _visitor.Response.StatusCode);
    }

    [Fact]
    public async Task AResultWithoutATemplateIsShownInTheGenericOneWithItsLinks()
    {
        await _visitor.Become("Clerk", "/lost-property/found-at/Crewe");
        Assert.Equal("Items found at", _visitor.Heading);
        Assert.Contains("False teeth, upper set only", _visitor.Main);

        await _visitor.Follow("All stations");

        Assert.Equal("Unclaimed items", _visitor.Heading);
    }

    [Fact]
    public async Task WhatAVisitorTypesIsShownAsTextAndNeverAsHtml()
    {
        await _visitor.Become("Clerk");
        await _visitor.Press("Hand in an item");

        await _visitor.Press("Hand it in", ("Category", "Hat"), ("Description", "<img src=x> & \"co\""), ("Station", "A & B/C?d"));
        Assert.Contains("<img src=x> & \"co\"", _visitor.Main);
        Assert.Empty(_visitor.Page.QuerySelectorAll("main img"));

        await _visitor.Follow("A & B/C?d");
        Assert.Contains("<img src=x> & \"co\"", _visitor.Main);
        Assert.Empty(_visitor.Page.QuerySelectorAll("main img"));
    }

    [Fact]
    public async Task EveryPageForbidsInlineScripts()
    {
        await _visitor.Open("/lost-property/unclaimed-items");

        Assert.Contains("default-src 'self'", _visitor.Response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task HtmxIsToldThatWhatAnswersAFormHasNoAddress()
    {
        await _visitor.Become("Clerk");
        Assert.False(_visitor.Response.Headers.Contains("HX-Push-Url"));

        await _visitor.Press("Hand in an item");

        Assert.Equal(["false"], _visitor.Response.Headers.GetValues("HX-Push-Url"));

        await _visitor.Post("/lost-property/HandInItem", []);
        Assert.Equal(HttpStatusCode.BadRequest, _visitor.Response.StatusCode);
        Assert.Equal(["false"], _visitor.Response.Headers.GetValues("HX-Push-Url"));
    }
}
