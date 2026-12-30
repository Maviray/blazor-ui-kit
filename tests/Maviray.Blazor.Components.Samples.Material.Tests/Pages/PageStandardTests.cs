using System.Reflection;
using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Samples.Material.Client.Pages;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

/// <summary>
///     The page standard: what every converted sample page has to meet.
/// </summary>
public class PageStandardTests : SampleTestBase
{
    // The shared components own the title, the code blocks and the tables, and the colors come from the theme.
    private static readonly Regex OWN_MARKUP = new(@"<(h1|pre|table)\b|\b(gray|slate)-\d{2,3}\b");

    public static TheoryData<Type> ConvertedPages =>
    [
        .. SamplePageCatalog.All.Select(entry => entry.Page).Where(page => !SamplePageCatalog.Pending.Contains(page))
    ];

    [Fact]
    public void Catalog_ListsEveryRoutedPage()
    {
        var routedPages = typeof(SamplePageBase).Assembly.GetTypes()
            .Where(type => type.IsDefined(typeof(RouteAttribute)) && type != typeof(NotFound));

        SamplePageCatalog.All.Select(entry => entry.Page).Should().BeEquivalentTo(routedPages);
    }

    [Theory(SkipTestWithoutData = true)]
    [MemberData(nameof(ConvertedPages))]
    public void Page_HasOneTitle(Type page)
    {
        var cut = RenderPage(page);

        cut.FindAll("h1").Select(heading => heading.TextContent.Trim()).Should().Equal(Entry(page).Title);
    }

    [Theory(SkipTestWithoutData = true)]
    [MemberData(nameof(ConvertedPages))]
    public void Page_HasItsTables(Type page)
    {
        var cut = RenderPage(page);

        cut.FindComponents<SampleParameterTable>().Select(table => table.Instance.Type)
            .Should().Equal(Entry(page).Tables);
    }

    [Theory(SkipTestWithoutData = true)]
    [MemberData(nameof(ConvertedPages))]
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

    [Theory(SkipTestWithoutData = true)]
    [MemberData(nameof(ConvertedPages))]
    public void Page_UsesTheSharedMarkup(Type page)
    {
        var path = Directory
            .GetFiles(Path.Combine(AppContext.BaseDirectory, "Pages"), $"{page.Name}.razor", SearchOption.AllDirectories)
            .Single();

        OWN_MARKUP.Matches(File.ReadAllText(path)).Select(match => match.Value).Should().BeEmpty();
    }

    private static SamplePageEntry Entry(Type page) => SamplePageCatalog.All.Single(entry => entry.Page == page);

    private IRenderedComponent<IComponent> RenderPage(Type page) =>
        Render(builder =>
        {
            builder.OpenComponent(0, page);
            builder.CloseComponent();
        });
}
