using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Material.Components.Display;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Components.NavBars;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Material.Components.Tabs;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests.Components;

/// <summary>
///     The inherited <c>Id</c>, <c>Class</c> and <c>Style</c> reach a component's root. <c>Title</c> is the tooltip of a
///     small component and has no effect on a container, where it would show over everything inside.
/// </summary>
public class RootParameterTests : ComponentTestBase
{
    private const string ID = "marker-id";
    private const string CLASS = "marker-class";
    private const string STYLE = "outline-width: 7px";
    private const string TITLE = "marker-title";

    public RootParameterTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<ICircuitStateService, CircuitStateService>();
    }

    public static TheoryData<Type> Roots =>
    [
        typeof(MaviCard), typeof(MaviPanel), typeof(MaviChip), typeof(MaviRadioGroup<string>), typeof(MaviRadioGroupItem<string>),
        typeof(MaviToastr), typeof(MaviMenuVertical), typeof(MaviAccordion), typeof(MaviAccordionItem), typeof(MaviTab),
        typeof(MaviSlider), typeof(MaviCssGridTable), typeof(MaviDatePicker), typeof(MaviTablePagination)
    ];

    // A radio button and a slider keep the id on their input, which their label points at.
    public static TheoryData<Type> RootsWithTheirOwnId =>
    [
        typeof(MaviCard), typeof(MaviPanel), typeof(MaviChip), typeof(MaviRadioGroup<string>), typeof(MaviToastr),
        typeof(MaviMenuVertical), typeof(MaviAccordion), typeof(MaviAccordionItem), typeof(MaviTab), typeof(MaviCssGridTable),
        typeof(MaviDatePicker), typeof(MaviTablePagination)
    ];

    public static TheoryData<Type> Containers =>
    [
        typeof(MaviRadioGroup<string>), typeof(MaviToastr), typeof(MaviMenuVertical), typeof(MaviAccordion),
        typeof(MaviBackdrop), typeof(MaviDialog), typeof(MaviDrawer), typeof(MaviButtonGroup), typeof(MaviInMemoryTable),
        typeof(MaviCssGridTable), typeof(MaviTabContent), typeof(MaviTabNavBar), typeof(TopNavBar), typeof(MaviDatePicker),
        typeof(MaviTablePagination)
    ];

    // The slider's Class stays on its range input, the element that takes the pointer.
    [Theory]
    [MemberData(nameof(Roots))]
    public void Class_IsRenderedOnce(Type componentType)
    {
        var cut = RenderComponent(componentType, "Class", CLASS);

        cut.FindAll($".{CLASS}").Should().ContainSingle();
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void Style_IsRenderedOnceOnTheRoot(Type componentType)
    {
        var cut = RenderComponent(componentType, "Style", STYLE);

        var styled = cut.FindAll($"[style*='{STYLE}']").Should().ContainSingle().Which;
        styled.ParentElement!.TagName.Should().Be(componentType == typeof(MaviAccordionItem) ? "DIV" : "BODY");
    }

    [Theory]
    [MemberData(nameof(RootsWithTheirOwnId))]
    public void Id_IsRenderedOnce(Type componentType)
    {
        var cut = RenderComponent(componentType, "Id", ID);

        cut.FindAll($"[id='{ID}']").Should().ContainSingle();
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void WithoutAnId_NoIdIsEmptyOrRepeated(Type componentType)
    {
        var cut = RenderComponent(componentType, null, null);

        var ids = cut.FindAll("[id]").Select(element => element.Id).ToList();

        ids.Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
    }

    [Theory]
    [InlineData(typeof(MaviChip))]
    [InlineData(typeof(MaviRadioGroupItem<string>))]
    public void Title_IsTheTooltipOfASmallComponent(Type componentType)
    {
        var cut = RenderComponent(componentType, "Title", TITLE);

        var titled = cut.FindAll($"[title='{TITLE}']").Should().ContainSingle().Which;
        titled.ParentElement!.TagName.Should().Be("BODY");
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void Title_IsNoTooltipOnAContainer(Type componentType)
    {
        var cut = RenderComponent(componentType, "Title", TITLE);

        cut.FindAll($"[title='{TITLE}']").Should().BeEmpty();
    }

    [Fact]
    public void Chip_WithoutATitle_KeepsItsTextAsTheTooltip()
    {
        var cut = Render<MaviChip>(p => p.Add(x => x.Text, "Draft"));

        cut.Find("div").GetAttribute("title").Should().Be("Draft");
    }

    private IRenderedComponent<Bunit.Rendering.ContainerFragment> RenderComponent(Type componentType, string? parameter, string? value) =>
        Render(builder =>
        {
            if (componentType == typeof(MaviAccordionItem))
            {
                builder.OpenComponent<MaviAccordion>(0);
                builder.AddAttribute(1, nameof(MaviAccordion.ChildContent), (RenderFragment)(item => Add(item, componentType, parameter, value)));
                builder.CloseComponent();
                return;
            }

            Add(builder, componentType, parameter, value);
        });

    private static void Add(RenderTreeBuilder builder, Type componentType, string? parameter, string? value)
    {
        builder.OpenComponent(0, componentType);

        if (parameter is not null)
        {
            builder.AddAttribute(1, parameter, value);
        }

        builder.CloseComponent();
    }
}
