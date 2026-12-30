namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

/// <summary>
///     What the standard expects of one page: its title, and the types that get a parameter table, in order.
/// </summary>
internal sealed record SamplePageEntry(Type Page, string Title, params Type[] Tables);
