using Maviray.Blazor.Components.Core.Models.Buttons;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components;
using Maviray.Blazor.Components.Material.Components.DataDisplay;
using Maviray.Blazor.Components.Material.Components.Display;
using Maviray.Blazor.Components.Material.Components.DataDisplay.Icons;
using Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Inputs;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Components.Spinner;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Material.Components.Tabs;
using Maviray.Blazor.Components.Samples.Material.Client.Pages;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Base;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.DataDisplay;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Editors;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Feedback;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Inputs;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Navigation;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.Surfaces;
using Maviray.Blazor.Components.Samples.Material.Client.Pages.TablesAndGrids;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Pages;

/// <summary>
///     Every routed page of the sample app, and the ones that don't meet the page standard yet.
/// </summary>
internal static class SamplePageCatalog
{
    public static IReadOnlyList<SamplePageEntry> All { get; } =
    [
        new(typeof(Home), "Blazor UI Kit"),
        new(typeof(PageTypography), "Typography"),
        new(typeof(PageCustomColors), "Theme Colors"),
        new(typeof(PageScreenSizes), "Screen Sizes"),
        new(typeof(PageLineIcons), "Line Icons"),
        new(typeof(PageMaviIcon), "MaviIcon", typeof(MaviIcon)),
        new(typeof(PageMaviProgress), "Progress", typeof(MaviProgressCircular), typeof(MaviProgressLinear)),
        new(typeof(PageMaviSpinners), "Spinners", typeof(MaviSpinnerBase), typeof(MaviSpinnerEqualizer)),
        new(typeof(PageMaviBadge), "MaviBadge", typeof(MaviBadge)),
        new(typeof(PageMaviChip), "MaviChip", typeof(MaviChip)),
        new(typeof(PageMaviAlert), "MaviAlert", typeof(MaviAlert)),
        new(typeof(PageMaviSkeleton), "MaviSkeleton", typeof(MaviSkeleton)),
        new(typeof(PageMaviToastr), "MaviToastr", typeof(MaviToastr), typeof(MaviToastNotification)),
        new(typeof(PageMaviAccordion), "MaviAccordion", typeof(MaviAccordion), typeof(MaviAccordionItem)),
        new(typeof(PageMaviBackdrop), "MaviBackdrop", typeof(MaviBackdrop)),
        new(typeof(PageMaviCard), "MaviCard", typeof(MaviCard)),
        new(typeof(PageMaviDialog), "MaviDialog", typeof(MaviDialog), typeof(MaviDialogBaseParameters)),
        new(typeof(PageMaviDrawer), "MaviDrawer", typeof(MaviDrawer)),
        new(typeof(PageMaviPanels), "MaviPanel", typeof(MaviPanel)),
        new(typeof(PageMaviDropDownMenu), "MaviDropDownMenu", typeof(MaviDropDownMenu), typeof(MenuItem)),
        new(typeof(PageMaviMenuVertical), "MaviMenuVertical", typeof(MaviMenuVertical), typeof(MenuItem), typeof(MenuItemGroup)),
        new(typeof(PageMaviTabs), "Tabs", typeof(MaviTabNavBar), typeof(MaviTab), typeof(MaviTabContent)),
        new(typeof(PageWysiwygEditor), "WysiwygEditor", typeof(WysiwygEditor)),
        new(typeof(PageMaviInMemoryTable), "MaviInMemoryTable", typeof(MaviInMemoryTable), typeof(TableParameters)),
        new(typeof(PageMaviButton), "Buttons", typeof(MaviButton), typeof(MaviButtonIcon)),
        new(typeof(PageMaviButtonGroup), "MaviButtonGroup", typeof(MaviButtonGroup), typeof(ButtonModel)),
        new(typeof(PageMaviLink), "MaviLink", typeof(MaviLink)),
        new(typeof(PageMaviCheckbox), "MaviCheckbox", typeof(MaviCheckbox)),
        new(typeof(PageMaviSwitch), "MaviSwitch", typeof(MaviSwitch)),
        new(typeof(PageMaviRadioGroup), "MaviRadioGroup", typeof(MaviRadioGroup<>), typeof(MaviRadioGroupItem<>)),
        new(typeof(PageMaviSlider), "MaviSlider", typeof(MaviSlider)),
        new(typeof(PageMaviInputString), "MaviInputString", typeof(MaviInputString)),
        new(typeof(PageMaviInputNumber), "MaviInputNumber", typeof(MaviInputNumber<>)),
        new(typeof(PageMaviInputDate), "MaviInputDate", typeof(MaviInputDate<>)),
        new(typeof(PageMaviTextArea), "MaviTextArea", typeof(MaviTextArea)),
        new(typeof(PageMaviDropdown), "MaviDropdown", typeof(MaviDropdown<,>)),
        new(typeof(PageMaviMultiSelect), "MaviMultiSelect", typeof(MaviMultiSelect<,>)),
        new(typeof(PageMaviAutocomplete), "MaviAutoComplete", typeof(MaviAutoComplete<>))
    ];

    /// <summary>
    ///     The pages that aren't converted yet. Converting a page removes its line.
    /// </summary>
    public static IReadOnlySet<Type> Pending { get; } = new HashSet<Type>
    {
        typeof(Home),
        typeof(PageTypography),
        typeof(PageCustomColors),
        typeof(PageScreenSizes),
        typeof(PageLineIcons),
        typeof(PageMaviIcon),
        typeof(PageMaviProgress),
        typeof(PageMaviSpinners),
        typeof(PageMaviBadge),
        typeof(PageMaviChip),
        typeof(PageMaviAlert),
        typeof(PageMaviSkeleton),
        typeof(PageMaviToastr),
        typeof(PageMaviAccordion),
        typeof(PageMaviBackdrop),
        typeof(PageMaviCard),
        typeof(PageMaviDialog),
        typeof(PageMaviDrawer),
        typeof(PageMaviPanels),
        typeof(PageMaviDropDownMenu),
        typeof(PageMaviMenuVertical),
        typeof(PageMaviTabs),
        typeof(PageWysiwygEditor),
        typeof(PageMaviInMemoryTable),
        typeof(PageMaviButton),
        typeof(PageMaviButtonGroup),
        typeof(PageMaviLink),
        typeof(PageMaviCheckbox),
        typeof(PageMaviSwitch),
        typeof(PageMaviRadioGroup),
        typeof(PageMaviSlider),
        typeof(PageMaviInputString),
        typeof(PageMaviInputNumber),
        typeof(PageMaviInputDate),
        typeof(PageMaviTextArea),
        typeof(PageMaviDropdown),
        typeof(PageMaviMultiSelect),
        typeof(PageMaviAutocomplete)
    };
}
