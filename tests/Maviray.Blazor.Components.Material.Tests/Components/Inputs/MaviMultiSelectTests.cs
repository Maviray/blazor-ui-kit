using System.ComponentModel.DataAnnotations;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Forms;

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

    [Theory]
    [InlineData("option", "Apple,Banana")]
    [InlineData("chip", "")]
    [InlineData("select all", "Apple,Apricot,Avocado,Banana")]
    [InlineData("clear all", "")]
    public async Task EachUserAction_BindsANewList_AndReportsItOnce(string action, string expected)
    {
        var original = new List<string> { "Apple" };
        var bound = new List<List<string>>();
        var reported = new List<List<string>?>();
        var model = new Basket { Fruits = original };
        var editContext = new EditContext(model);
        var notifications = 0;
        editContext.OnFieldChanged += (_, _) => notifications++;
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, model.Fruits, v => { model.Fruits = v; bound.Add(v!); }, () => model.Fruits!)
            .Add(x => x.OnSelectionChanged, args => reported.Add(args.Value))
            .Add(x => x.Items, Fruits));

        await ActAsync(cut, action);

        bound.Should().ContainSingle().Which.Should().NotBeSameAs(original);
        bound[0].Should().Equal(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
        reported.Should().ContainSingle().Which.Should().BeSameAs(bound[0]);
        notifications.Should().Be(1);
        original.Should().Equal("Apple");
    }

    // Opens the list first, except for a chip's remove button, which the closed field has.
    private static async Task ActAsync(IRenderedComponent<MaviMultiSelect<string, string>> cut, string action)
    {
        if (action == "chip")
        {
            await cut.Find("button[aria-label='Remove Apple']").ClickAsync(new());
            return;
        }

        await cut.Find($"#{ID}").ClickAsync(new());

        var target = action == "option"
            ? cut.Find($"#{ID}-option-3")
            : cut.FindAll("button").Single(b => b.TextContent.Trim().Equals(action, StringComparison.OrdinalIgnoreCase));

        await target.ClickAsync(new());
    }

    [Fact]
    public void NullValue_StaysNull_AndTheFieldUnmodified()
    {
        var model = new Basket();
        var editContext = new EditContext(model);

        var cut = RenderBasket(model, editContext);

        model.Fruits.Should().BeNull();
        _changes.Should().Be(0);
        editContext.IsModified().Should().BeFalse();
        cut.FindAll("[aria-label^=Remove]").Should().BeEmpty();
    }

    [Fact]
    public async Task RequiredList_NeverTouched_FailsValidation()
    {
        var model = new Basket();
        var editContext = new EditContext(model);
        editContext.EnableDataAnnotationsValidation(Services);
        var cut = RenderBasket(model, editContext);

        var valid = true;
        await cut.InvokeAsync(() => valid = editContext.Validate());

        valid.Should().BeFalse();
    }

    // Removing the last choice gives the app's property back what it held before the first one.
    [Theory]
    [InlineData(true, "option")]
    [InlineData(true, "chip")]
    [InlineData(true, "clear all")]
    [InlineData(false, "option")]
    [InlineData(false, "chip")]
    [InlineData(false, "clear all")]
    public async Task EmptiedSelection_IsNullOnlyWhenTheValueStartedNull(bool startsNull, string action)
    {
        var model = new Basket { Fruits = startsNull ? null : [] };
        List<string>? reported = null;
        var cut = RenderBasket(model, new EditContext(model), args => reported = args);
        await cut.Find($"#{ID}").ClickAsync(new());
        await cut.Find($"#{ID}-option-0").ClickAsync(new());

        switch (action)
        {
            case "option":
                await cut.Find($"#{ID}-option-0").ClickAsync(new());
                break;
            case "chip":
                await cut.Find("button[aria-label='Remove Apple']").ClickAsync(new());
                break;
            default:
                await cut.FindAll("button").Single(b => b.TextContent.Trim() == "Clear All").ClickAsync(new());
                break;
        }

        if (startsNull)
        {
            model.Fruits.Should().BeNull();
        }
        else
        {
            model.Fruits.Should().NotBeNull().And.BeEmpty();
        }

        _changes.Should().Be(2);
        reported.Should().NotBeNull().And.BeEmpty("the callback reports the selection, which is empty");
    }

    [Fact]
    public async Task EmptiedSelection_FollowsAnEmptyListTheAppSetLater()
    {
        var model = new Basket();
        var cut = RenderBasket(model, new EditContext(model));
        await cut.Find($"#{ID}").ClickAsync(new());
        await cut.Find($"#{ID}-option-0").ClickAsync(new());

        model.Fruits = [];
        cut.Render(p => p.Add(x => x.Value, model.Fruits));
        await cut.Find($"#{ID}-option-1").ClickAsync(new());
        await cut.Find($"#{ID}-option-1").ClickAsync(new());

        model.Fruits.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task EnumOptionsAndChips_ShowTheirDisplayNames()
    {
        List<Shade> value = [Shade.DeepRed];
        var cut = Render<MaviMultiSelect<Shade, Shade>>(p => p
            .Add(x => x.Id, ID)
            .Add(x => x.Value, value)
            .Add(x => x.ValueExpression, () => value)
            .Add(x => x.Items, Enum.GetValues<Shade>()));

        cut.Find($"#{ID} button").GetAttribute("aria-label").Should().Be("Remove Deep red");
        await cut.Find($"#{ID}").ClickAsync(new());

        cut.FindAll("[role=option]").Select(o => o.TextContent.Trim()).Should().Equal("Deep red", "Blue");
    }

    private enum Shade
    {
        [Display(Name = "Deep red")] DeepRed,
        Blue
    }

    [Fact]
    public void Title_IsTheTooltipOfTheTrigger()
    {
        var cut = RenderFruits([], p => p.Add(x => x.Title, "Pick at least one"));

        cut.Find($"#{ID}").GetAttribute("title").Should().Be("Pick at least one");
    }

    private int _changes;

    private IRenderedComponent<MaviMultiSelect<string, string>> RenderBasket(
        Basket model,
        EditContext editContext,
        Action<List<string>?>? selectionChanged = null) =>
        Render<MaviMultiSelect<string, string>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, model.Fruits, v => { model.Fruits = v; _changes++; }, () => model.Fruits!)
            .Add(x => x.OnSelectionChanged, args => selectionChanged?.Invoke(args.Value))
            .Add(x => x.Items, Fruits));

    private sealed class Basket
    {
        [Required]
        public List<string>? Fruits { get; set; }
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
