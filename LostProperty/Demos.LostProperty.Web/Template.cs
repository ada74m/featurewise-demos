using Microsoft.AspNetCore.Components;

namespace Demos.LostProperty.Web;

// What a page for a result inherits. The result it's for is its type parameter: a query's result, or one
// case of a command's.
public abstract class Template<TResult> : ComponentBase
{
    [Parameter, EditorRequired]
    public required TResult Result { get; set; }

    // "4 Nov", as the office writes its dates.
    protected static string Day(DateTimeOffset date) => date.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
}
