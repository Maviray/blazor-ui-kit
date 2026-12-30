using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class MaviMultiSelectTests : ComponentTestBase
{
    private const string ID = "fruits";

    private static readonly string[] Fruits = ["Apple", "Apricot", "Avocado", "Banana"];

    public MaviMultiSelectTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Theory]
    [InlineData(2, 2, "+2")]
    [InlineData(3, 3, "+1")]
    [InlineData(4, 4, null)]
    [InlineData(0, 4, null)]
    public void MaxVisibleChips_DrawsThatManyChips_AndCountsTheRest(int limit, int chips, string? count)
    {
        var cut = RenderFruits([.. Fruits], p => p.Add(x => x.MaxVisibleChips, limit));

        ChipNames(cut).Should().Equal(Fruits.Take(chips));
        var trigger = cut.Find($"#{ID}").TextContent;
        if (count is null)
        {
            trigger.Should().NotContain("+");
        }
        else
        {
            trigger.Should().Contain(count);
        }
    }

    [Fact]
    public void MaxVisibleChips_DefaultsToThree()
    {
        var cut = RenderFruits([.. Fruits]);

        ChipNames(cut).Should().Equal("Apple", "Apricot", "Avocado");
    }

    private IRenderedComponent<MaviMultiSelect<string, string>> RenderFruits(
        List<string>? value,
        Action<ComponentParameterCollectionBuilder<MaviMultiSelect<string, string>>>? configure = null) =>
        Render<MaviMultiSelect<string, string>>(p =>
        {
            p.Add(x => x.Id, ID)
                .Add(x => x.Value, value)
                .Add(x => x.ValueExpression, () => _value)
                .Add(x => x.Items, Fruits);
            configure?.Invoke(p);
        });

    // The text of each chip the trigger draws.
    private static IEnumerable<string> ChipNames(IRenderedComponent<MaviMultiSelect<string, string>> cut) =>
        cut.FindAll($"#{ID} button[aria-label^=Remove]").Select(b => b.GetAttribute("aria-label")!["Remove ".Length..]);

    private readonly List<string> _value = [];
}
