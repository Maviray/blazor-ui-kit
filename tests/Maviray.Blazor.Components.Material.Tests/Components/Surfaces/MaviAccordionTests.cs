using AngleSharp.Dom;
using Bunit;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Surfaces;

public class MaviAccordionTests : ComponentTestBase
{
    [Fact]
    public void HeaderButton_SaysWhetherItsSectionIsOpen()
    {
        var cut = Render<MaviAccordion>(p => p.AddChildContent<MaviAccordionItem>(item => item.Add(x => x.Title, "General")));

        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");

        cut.Find("button").Click();

        cut.Find("button").GetAttribute("aria-expanded").Should().Be("true");

        cut.Find("button").Click();

        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Header_KeepsOneBackground_AndOnlyItsTextTakesTheScheme(ThemeColorScheme scheme)
    {
        var header = RenderAccordion(p => p.Add(x => x.ColorScheme, scheme)).Find("h3 button");

        header.ClassList.Should().Contain(["bg-(--theme-light-one)", "hover:bg-(--theme-light-two)"]);
        header.ClassList.Should().Contain(ThemeRoleClasses.For(scheme).OnTonal);
        header.ClassList.Should().NotContain(ThemeRoleClasses.For(scheme).Tonal);
    }

    [Fact]
    public void OpenSection_IsWhite_WithALineUnderItsHeader()
    {
        var cut = RenderAccordion();

        cut.Find("h3 button").Click();

        cut.Find("[role=region]").ClassList.Should().Contain(["bg-(--color-white)", "border-t", LINE_COLOR]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Frame_HasOneThinGrayBorder_AndNoShadow(ThemeColorScheme scheme)
    {
        var cut = RenderAccordion(p => p.Add(x => x.ColorScheme, scheme));
        cut.Find("h3 button").Click();

        Root(cut).ClassList.Should().Contain(["border", LINE_COLOR]);
        cut.Markup.Should().NotContain("shadow");
        cut.Markup.Should().NotContain(ThemeRoleClasses.For(scheme).TonalBorder);
    }

    [Fact]
    public void Dividers_DrawTheSameLineUnderEachItem_ExceptTheLast()
    {
        var items = Root(RenderAccordion()).Children;

        items[0].ClassList.Should().Contain(["border-b", LINE_COLOR]);
        items[1].ClassList.Should().NotContain("border-b");
    }

    [Fact]
    public void NoDividers_DrawsNoLineUnderAnItem()
    {
        var items = Root(RenderAccordion(p => p.Add(x => x.Dividers, false))).Children;

        items.Should().AllSatisfy(item => item.ClassList.Should().NotContain("border-b"));
    }

    // Without this, a last item that doesn't set IsLast shows its divider right above the accordion's own border.
    [Fact]
    public void Frame_DropsTheDividerOfItsLastItem_AlsoWithoutIsLast()
    {
        Root(RenderAccordion()).ClassList.Should().Contain("*:last:border-b-0");
    }

    // The accordion clips what sticks out of it, so an outline around the header would be cut off.
    [Fact]
    public void Header_DrawsItsFocusOutlineInside()
    {
        RenderAccordion().Find("h3 button").ClassList.Should().Contain("focus-visible:-outline-offset-2");
    }

    [Theory]
    [InlineData("bg-(--theme-light-one)")]
    [InlineData("focus-visible:-outline-offset-2")]
    [InlineData("hover:bg-(--theme-light-two)")]
    [InlineData("bg-(--color-white)")]
    [InlineData(LINE_COLOR)]
    [InlineData("*:last:border-b-0")]
    public void Stylesheet_HasTheClass(string className) =>
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector(className));

    private const string LINE_COLOR = "border-(--theme-light-four)";

    private static IElement Root(IRenderedComponent<MaviAccordion> cut) => cut.Find("[role=presentation]");

    private IRenderedComponent<MaviAccordion> RenderAccordion(
        Action<ComponentParameterCollectionBuilder<MaviAccordion>>? configure = null) =>
        Render<MaviAccordion>(p =>
        {
            configure?.Invoke(p);
            p.AddChildContent<MaviAccordionItem>(item => item
                .Add(x => x.Title, "General")
                .Add(x => x.SubTitle, "Name and language")
                .AddChildContent("General settings"));
            p.AddChildContent<MaviAccordionItem>(item => item
                .Add(x => x.Title, "Security")
                .Add(x => x.IsLast, true)
                .AddChildContent("Security settings"));
        });
}
