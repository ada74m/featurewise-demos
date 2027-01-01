using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Primitives;

namespace Demos.Web;

// The forms sent in the last minute, and what came of each, so one sent twice, by a double click or an
// impatient second press, does its work once and gets the same answer both times. Every form is made with a
// key of its own. One that comes back with the same key and different contents, as after pressing Back and
// changing something, is another form. They're kept in memory, so this works for one process only.
public class SentForms(TimeProvider clock)
{
    // The field that holds a form's key.
    public const string KeyField = "form-key";

    private static readonly TimeSpan Remembered = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, Sent> _sent = new();

    private record Sent(DateTimeOffset At, Lazy<Task<object?>> Answer);

    // What identifies this sending: who sent it, where, and everything in it. Null for a form without a key.
    public static string? IdOf(HttpContext http, IFormCollection form)
    {
        if (StringValues.IsNullOrEmpty(form[KeyField]))
            return null;

        // The antiforgery token is left out: it says nothing about what was asked for.
        var contents = form.Where(field => field.Key != "__RequestVerificationToken").OrderBy(field => field.Key, StringComparer.Ordinal)
            .SelectMany(field => new[] { field.Key }.Concat(field.Value.Select(value => value ?? "")));
        var all = new[] { http.User.Identity?.Name ?? "", http.Request.Path.ToString() }.Concat(contents);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\0', all))));
    }

    // Does the work, or waits for the answer if the same form is already being dealt with, or has been.
    // Work that fails is forgotten, so the form can be sent again.
    public async Task<object?> Once(string id, Func<Task<object?>> work)
    {
        var now = clock.GetUtcNow();
        foreach (var (old, _) in _sent.Where(sent => sent.Value.At < now - Remembered))
            _sent.TryRemove(old, out _);

        var sent = _sent.GetOrAdd(id, _ => new Sent(now, new Lazy<Task<object?>>(work)));
        try
        {
            return await sent.Answer.Value;
        }
        catch
        {
            _sent.TryRemove(KeyValuePair.Create(id, sent));
            throw;
        }
    }
}
