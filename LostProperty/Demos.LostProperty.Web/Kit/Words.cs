using System.Text.RegularExpressions;

namespace Demos.LostProperty.Web.Kit;

// The code's names as words for a page, when nobody has written any.
public static partial class Words
{
    // "HandedInAt" as "Handed in at", and "$case" as "Case".
    public static string From(string name)
    {
        var words = InnerCapital().Replace(name.TrimStart('$'), match => $" {match.Value.ToLowerInvariant()}");
        return char.ToUpperInvariant(words[0]) + words[1..];
    }

    // "LinkToYourReports" as "Your reports".
    public static string FromLink(string name) =>
        From(name.StartsWith("LinkTo") && name.Length > "LinkTo".Length ? name["LinkTo".Length..] : name);

    [GeneratedRegex("(?<=[a-z])[A-Z]")]
    private static partial Regex InnerCapital();
}
