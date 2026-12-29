using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Demos.LostProperty.Web.Tests;

// A visitor with a browser that runs no scripts: reads pages, follows the anchors on them and sends their
// forms, so a test goes only where the pages lead.
public sealed class Visitor : IDisposable
{
    private readonly WebApplicationFactory<Program> _website = new();

    public Visitor() => Client = _website.CreateClient();

    public HttpClient Client { get; }

    public IHtmlDocument Page { get; private set; } = null!;

    public HttpResponseMessage Response { get; private set; } = null!;

    public string Address => Response.RequestMessage!.RequestUri!.PathAndQuery;

    public string Heading => Page.QuerySelector("h1")!.TextContent;

    public string? Notice => Page.QuerySelector("[role=status]")?.TextContent;

    public string Main => Page.QuerySelector("main")!.TextContent;

    public Task Open(string address) => Read(Client.GetAsync(address));

    public async Task Become(string persona, string address = "/lost-property/unclaimed-items")
    {
        await Open(address);
        await Press(persona);
    }

    public Task Follow(string anchor) =>
        Open(Page.QuerySelectorAll("a").Single(a => a.TextContent == anchor).GetAttribute("href")!);

    // Fills in the fields of the form that the button belongs to, and presses it.
    public Task Press(string button, params (string Name, string Value)[] fields)
    {
        var form = FormOf(button) ?? throw new InvalidOperationException($"no button says {button}");
        var values = form.QuerySelectorAll<IHtmlInputElement>("input").ToDictionary(input => input.Name!, input => input.Value);
        foreach (var (name, value) in fields)
            values[name] = value;
        return Post(form.GetAttribute("action")!, values);
    }

    public Task Post(string address, Dictionary<string, string> values) =>
        Read(Client.PostAsync(address, new FormUrlEncodedContent(values)));

    public IElement? FormOf(string button) =>
        Page.QuerySelectorAll("button").SingleOrDefault(element => element.TextContent == button)?.Closest("form");

    public void Dispose()
    {
        Client.Dispose();
        _website.Dispose();
    }

    private async Task Read(Task<HttpResponseMessage> request)
    {
        Response = await request;
        Page = new HtmlParser().ParseDocument(await Response.Content.ReadAsStringAsync());
    }
}
