using System.Reflection;
using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Samples.Material.Client.Pages;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Base;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Editors;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Surfaces;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

/// <summary>
///     The page standard: what every sample page has to meet.
/// </summary>
public class PageStandardTests : SampleTestBase
{
    // The shared components own the headings, the code blocks, the tables and the bullet lists, and the colors come from
    // the theme.
    private static readonly Regex OWN_MARKUP = new(@"<(h[1-3]|pre|table)\b|\blist-disc\b|\b(gray|slate)-\d{2,3}\b");

    // Pages whose demos or snippets have an h2 or h3 of their own.
    private static readonly Type[] HEADING_DEMOS =
    [
        typeof(PageTypography), // The usage snippet puts a headline style on an h2.
        typeof(PageMaviDrawer), // The settings drawer's form has a heading above each group of fields.
        typeof(PageWysiwygEditor) // A button puts HTML with an h2 into the editor, and the demo's preview has a heading.
    ];

    public static TheoryData<Type> CatalogPages => [.. SamplePageCatalog.All.Select(entry => entry.Page)];

    [Fact]
    public void Catalog_ListsEveryRoutedPage()
    {
        var routedPages = typeof(SamplePageBase).Assembly.GetTypes()
            .Where(type => type.IsDefined(typeof(RouteAttribute)) && type != typeof(NotFound));

        SamplePageCatalog.All.Select(entry => entry.Page).Should().BeEquivalentTo(routedPages);
    }

    [Theory]
    [MemberData(nameof(CatalogPages))]
    public void Page_HasOneTitle(Type page)
    {
        var cut = RenderPage(page);

        cut.FindAll("h1").Select(heading => heading.TextContent.Trim()).Should().Equal(Entry(page).Title);
    }

    [Theory]
    [MemberData(nameof(CatalogPages))]
    public void Page_HasItsTables(Type page)
    {
        var cut = RenderPage(page);

        cut.FindComponents<SampleParameterTable>().Select(table => table.Instance.Type)
            .Should().Equal(Entry(page).Tables);
    }

    [Theory]
    [MemberData(nameof(CatalogPages))]
    public void Page_DescribesEveryParameter(Type page)
    {
        var tables = RenderPage(page).FindComponents<SampleParameterTable>().Select(table => table.Instance);
        var problems = new List<string>();

        foreach (var table in tables)
        {
            problems.AddRange(table.Rows
                .Where(row => string.IsNullOrWhiteSpace(row.Description))
                .Select(row => $"{table.Type.Name}: {row.Name} has no description"));

            problems.AddRange((table.Descriptions?.Keys ?? [])
                .Except(table.Rows.Select(row => row.Name))
                .Select(name => $"{table.Type.Name}: the description of {name} names no row"));
        }

        string.Join("; ", problems).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(CatalogPages))]
    public void Page_UsesTheSharedMarkup(Type page)
    {
        var path = Directory
            .GetFiles(Path.Combine(AppContext.BaseDirectory, "Pages"), $"{page.Name}.razor", SearchOption.AllDirectories)
            .Single();

        OWN_MARKUP.Matches(File.ReadAllText(path)).Select(match => match.Value)
            .Except(HEADING_DEMOS.Contains(page) ? ["<h2", "<h3"] : [])
            .Should().BeEmpty();
    }

    private static SamplePageEntry Entry(Type page) => SamplePageCatalog.All.Single(entry => entry.Page == page);

    private IRenderedComponent<IComponent> RenderPage(Type page) =>
        Render(builder =>
        {
            builder.OpenComponent(0, page);
            builder.CloseComponent();
        });
}
