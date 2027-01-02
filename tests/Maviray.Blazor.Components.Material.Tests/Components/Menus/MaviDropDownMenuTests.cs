using AngleSharp.Dom;
using Bunit.TestDoubles;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Menus;

/// <summary>
///     The drop-down menu is a menu button (WAI-ARIA APG): a button with <c>aria-haspopup="menu"</c> opens a menu
///     whose items are buttons, or links when they have an address. Enter, Space, Down or a click opens it on the
///     first item and Up on the last; Down and Up cycle through the items, Home and End go to the ends, typed letters
///     jump to the next item that starts with them, Escape closes it and returns focus to the button, and Tab closes it.
/// </summary>
public class MaviDropDownMenuTests : ComponentTestBase
{
    private const string ID = "actions";
    private const string TRIGGER = "#actions-button";
    private const string MENU = "#actions-menu";
    private const string MENU_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviMenuJsInterop.js";
    private const string REGISTER_OUTSIDE_CLICK = "registerGlobalOutsideClickListener";
    private const string UNREGISTER_OUTSIDE_CLICK = "unregisterGlobalOutsideClickListener";

    private readonly FakeTimeProvider _time = new();
    private readonly List<MenuItem> _clicked = [];

    private readonly MenuItem[] _items =
    [
        new() { Key = "copy", Title = "Copy" },
        new() { Key = "cut", Title = "Cut" },
        new() { Key = "paste", Title = "Paste", Disabled = true },
        new() { Key = "help", Title = "Help", NavigateTo = "/help" }
    ];

    private ElementReferenceNames _references = null!;

    public MaviDropDownMenuTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void Trigger_IsMenuButton()
    {
        var cut = RenderMenu();

        var trigger = cut.Find(TRIGGER);
        trigger.TagName.Should().Be("BUTTON");
        trigger.GetAttribute("type").Should().Be("button");
        trigger.GetAttribute("aria-haspopup").Should().Be("menu");
        trigger.GetAttribute("aria-expanded").Should().Be("false");
        trigger.GetAttribute("aria-controls").Should().Be("actions-menu");
        cut.FindAll(MENU).Should().BeEmpty("a closed menu renders no items");

        trigger.Click();

        cut.Find(TRIGGER).GetAttribute("aria-expanded").Should().Be("true");
        var menu = cut.Find(MENU);
        menu.GetAttribute("role").Should().Be("menu");
        menu.GetAttribute("aria-labelledby").Should().Be("actions-button");
    }

    [Fact]
    public void Enter_OpensAndFocusesFirstItem()
    {
        var cut = RenderMenu();

        // The browser turns Enter on a button into a click, so the menu opens on the click, once.
        cut.Find(TRIGGER).KeyDown(Key.Enter);
        cut.Find(TRIGGER).Click();

        IsOpen(cut).Should().BeTrue();
        JSInterop.VerifyFocusAsyncInvoke();
        _references.LastFocused(JSInterop).Should().Be("Copy");
    }

    [Fact]
    public void ArrowDown_OpensAndFocusesFirstItem()
    {
        var cut = RenderMenu();

        cut.Find(TRIGGER).KeyDown(Key.Down);

        IsOpen(cut).Should().BeTrue();
        _references.LastFocused(JSInterop).Should().Be("Copy");
    }

    [Fact]
    public void ArrowUp_OpensAndFocusesLastItem()
    {
        var cut = RenderMenu();

        cut.Find(TRIGGER).KeyDown(Key.Up);

        IsOpen(cut).Should().BeTrue();
        JSInterop.VerifyFocusAsyncInvoke();
        _references.LastFocused(JSInterop).Should().Be("Help");
    }

    [Fact]
    public void Click_OpensAndFocusesFirstItem_AndASecondClickCloses()
    {
        var cut = RenderMenu();

        cut.Find(TRIGGER).Click();

        IsOpen(cut).Should().BeTrue();
        _references.LastFocused(JSInterop).Should().Be("Copy");

        var focusCalls = ElementReferenceNames.FocusCalls(JSInterop);
        cut.Find(TRIGGER).Click();

        IsOpen(cut).Should().BeFalse();
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(focusCalls, "the click left focus on the button");
    }

    [Fact]
    public void Items_HaveMenuRoles()
    {
        var cut = Open();

        var items = cut.FindAll($"{MENU} > *");
        items.Should().HaveCount(4);
        items.Should().OnlyContain(item => item.GetAttribute("role") == "menuitem" && item.GetAttribute("tabindex") == "-1");

        items[0].TagName.Should().Be("BUTTON");
        items[0].GetAttribute("type").Should().Be("button");
        items[0].HasAttribute("aria-disabled").Should().BeFalse();

        items[2].TagName.Should().Be("BUTTON");
        items[2].GetAttribute("aria-disabled").Should().Be("true");
        items[2].HasAttribute("disabled").Should().BeFalse("a disabled item can still be focused");

        items[3].TagName.Should().Be("A", "an item with an address is a link");
        items[3].GetAttribute("href").Should().Be("/help");
    }

    [Fact]
    public void ArrowDown_WrapsAround()
    {
        var cut = RenderMenu();
        cut.Find(TRIGGER).KeyDown(Key.Up);

        Item(cut, "Help").KeyDown(Key.Down);
        _references.LastFocused(JSInterop).Should().Be("Copy");

        Item(cut, "Copy").KeyDown(Key.Up);
        _references.LastFocused(JSInterop).Should().Be("Help");

        Item(cut, "Help").KeyDown(Key.Up);
        _references.LastFocused(JSInterop).Should().Be("Paste", "a disabled item stays in the cycle");
    }

    // On Blazor Server, focus reaches the next item a round trip or two after a key, so a key pressed in between
    // still arrives on the item that had focus. It moves on from the active item, not from that one.
    [Fact]
    public void QuickArrows_MoveFromTheActiveItem_BeforeFocusCatchesUp()
    {
        var cut = Open();

        Item(cut, "Copy").KeyDown(Key.Down);
        Item(cut, "Copy").KeyDown(Key.Down);

        _references.LastFocused(JSInterop).Should().Be("Paste", "the second Down moves on from Cut");
    }

    [Fact]
    public void QuickTyping_BuildsOneSearch_BeforeFocusCatchesUp()
    {
        var cut = RenderMenu(items:
        [
            new() { Key = "print", Title = "Print" },
            new() { Key = "archive", Title = "Archive" },
            new() { Key = "paste", Title = "Paste" }
        ]);
        cut.Find(TRIGGER).Click();

        Item(cut, "Print").KeyDown(Key.Get('p'));
        Item(cut, "Print").KeyDown(Key.Get('a'));

        _references.LastFocused(JSInterop).Should().Be("Paste", "\"p\" and \"a\" form one search for \"pa\"");
    }

    [Fact]
    public void QuickArrowsOnTheButton_MoveThroughTheOpenMenu_BeforeFocusCatchesUp()
    {
        var cut = RenderMenu();

        cut.Find(TRIGGER).KeyDown(Key.Down);
        cut.Find(TRIGGER).KeyDown(Key.Down);
        _references.LastFocused(JSInterop).Should().Be("Cut", "the second Down moves on instead of opening the menu again");

        cut.Find(TRIGGER).KeyDown(Key.Up);
        _references.LastFocused(JSInterop).Should().Be("Copy");
        IsOpen(cut).Should().BeTrue();
    }

    [Fact]
    public void PressingADisabledItem_MakesItTheActiveItem()
    {
        var cut = Open();

        // The pointer focuses the item it presses, and a disabled item leaves the menu open.
        Item(cut, "Paste").PointerDown();
        Item(cut, "Paste").Click();
        Item(cut, "Paste").KeyDown(Key.Down);

        _references.LastFocused(JSInterop).Should().Be("Help");
    }

    [Fact]
    public void HomeEnd_MoveToEnds()
    {
        var cut = Open();

        Item(cut, "Copy").KeyDown(Key.End);
        _references.LastFocused(JSInterop).Should().Be("Help");

        Item(cut, "Help").KeyDown(Key.Home);
        _references.LastFocused(JSInterop).Should().Be("Copy");
    }

    [Fact]
    public void Escape_ClosesAndFocusesTrigger()
    {
        var cut = Open();

        Item(cut, "Copy").KeyDown(Key.Down);
        Item(cut, "Cut").KeyDown(Key.Escape);

        IsOpen(cut).Should().BeFalse();
        _references.LastFocused(JSInterop).Should().Be("actions-button");
        _clicked.Should().BeEmpty();
    }

    [Fact]
    public void Tab_Closes()
    {
        var cut = Open();
        var focusCalls = ElementReferenceNames.FocusCalls(JSInterop);

        Item(cut, "Copy").KeyDown(Key.Tab);

        IsOpen(cut).Should().BeFalse();
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(focusCalls, "Tab moves focus on by itself");
        _clicked.Should().BeEmpty();
    }

    [Fact]
    public void TypeAhead_FocusesMatchingItem()
    {
        var cut = Open();

        Item(cut, "Copy").KeyDown(Key.Get('h'));
        _references.LastFocused(JSInterop).Should().Be("Help");

        Item(cut, "Help").KeyDown(Key.Get('c'));
        _references.LastFocused(JSInterop).Should().Be("Copy", "the search wraps around");

        Item(cut, "Copy").KeyDown(Key.Get('c'));
        _references.LastFocused(JSInterop).Should().Be("Cut", "repeating a letter steps through its matches");

        _time.Advance(TimeSpan.FromSeconds(1));
        Item(cut, "Cut").KeyDown(Key.Get('P'));
        _references.LastFocused(JSInterop).Should().Be("Paste", "a disabled item can be focused");
        IsOpen(cut).Should().BeTrue();
    }

    // The item's action may have sent the focus elsewhere, such as to the first field of a row it added. Only the
    // browser knows, so the script gives it back to the button, and only when nothing else has it.
    [Fact]
    public void ItemClick_SelectsCloses_AndLeavesTheFocusToTheScript()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = Open();
        var focusCalls = ElementReferenceNames.FocusCalls(JSInterop);

        // Enter and Space on a button item are its click.
        Item(cut, "Cut").KeyDown(Key.Enter);
        Item(cut, "Cut").Click();

        _clicked.Should().ContainSingle().Which.Key.Should().Be("cut");
        IsOpen(cut).Should().BeFalse();
        cut.WaitForAssertion(() => module.Invocations["focusTriggerIfFree"].Should().HaveCount(1));
        _references.NameOf(module.Invocations["focusTriggerIfFree"][0].Arguments.Should().ContainSingle().Subject).Should().Be(ID);
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(focusCalls, "the button isn't focused whatever the page did");
    }

    [Fact]
    public void ItemClick_WhenTheScriptFails_FocusesTheTrigger()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        module.SetupVoid("focusTriggerIfFree", _ => true).SetException(new JSException("the script failed"));
        var cut = Open();

        Item(cut, "Cut").Click();

        cut.WaitForAssertion(() => _references.LastFocused(JSInterop).Should().Be("actions-button"));
    }

    // Escape changes nothing on the page, and a link goes to its address.
    [Fact]
    public void OnlyAChoice_AsksWhetherTheFocusIsFree()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = Open();

        Item(cut, "Copy").KeyDown(Key.Escape);
        _references.LastFocused(JSInterop).Should().Be("actions-button");

        cut.Find(TRIGGER).Click();
        Item(cut, "Help").Click();
        IsOpen(cut).Should().BeFalse();

        module.Invocations["focusTriggerIfFree"].Should().BeEmpty();
    }

    [Fact]
    public void DisabledItem_DoesNothing()
    {
        var cut = Open();
        var focusCalls = ElementReferenceNames.FocusCalls(JSInterop);

        Item(cut, "Paste").Click();
        Item(cut, "Paste").KeyDown(Key.Space);

        _clicked.Should().BeEmpty();
        IsOpen(cut).Should().BeTrue();
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(focusCalls);
    }

    [Fact]
    public void Space_OnLinkItem_FollowsTheLink()
    {
        var navigation = (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();
        var cut = Open();

        Item(cut, "Help").KeyDown(Key.Space);

        navigation.Uri.Should().EndWith("/help");
        navigation.History.Should().ContainSingle().Which.Options.ForceLoad.Should().BeFalse();
        _clicked.Should().ContainSingle().Which.Key.Should().Be("help");
        IsOpen(cut).Should().BeFalse();
    }

    // A link item is a real link that navigates by itself, so the menu never navigates for a click. With
    // RequireFullPageReload it has target="_top": Blazor's router leaves it to the browser, which loads the page, and
    // Ctrl or a middle click still opens it in a new tab.
    [Fact]
    public void FullReloadLinkItem_IsLeftToTheBrowser_AndRaisesItemClicked()
    {
        var navigation = (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();
        var cut = RenderMenu(items: [.. _items, new() { Key = "reload", Title = "Reload", NavigateTo = "/reload", RequireFullPageReload = true }]);
        cut.Find(TRIGGER).Click();

        Item(cut, "Reload").GetAttribute("target").Should().Be("_top");
        Item(cut, "Help").HasAttribute("target").Should().BeFalse("the router follows an ordinary link");

        Item(cut, "Reload").Click();

        _clicked.Should().ContainSingle().Which.Key.Should().Be("reload");
        navigation.History.Should().BeEmpty("the browser follows the link");
    }

    [Fact]
    public void Space_OnFullReloadLinkItem_LoadsThePage()
    {
        var navigation = (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();
        var cut = RenderMenu(items: [.. _items, new() { Key = "reload", Title = "Reload", NavigateTo = "/reload", RequireFullPageReload = true }]);
        cut.Find(TRIGGER).Click();

        Item(cut, "Reload").KeyDown(Key.Space);

        var navigated = navigation.History.Should().ContainSingle().Subject;
        navigated.Uri.Should().EndWith("/reload");
        navigated.Options.ForceLoad.Should().BeTrue();
        _clicked.Should().ContainSingle().Which.Key.Should().Be("reload");
    }

    [Fact]
    public void Hover_DoesNotChangeWeight()
    {
        var cut = Open();

        var elements = cut.FindAll($"{TRIGGER}, {MENU} > *");
        elements.Should().HaveCount(5);
        elements.SelectMany(element => element.ClassList).Should().NotContain(cssClass => cssClass.StartsWith("hover:font-"));
    }

    [Fact]
    public void Chevron_PointsDownWhenClosed()
    {
        var cut = RenderMenu(p => p.Add(x => x.DisplayIcons, true));

        cut.Find($"{TRIGGER} [data-icon]").GetAttribute("data-icon").Should().Be("ChevronDown");

        cut.Find(TRIGGER).Click();

        cut.Find($"{TRIGGER} [data-icon]").GetAttribute("data-icon").Should().Be("ChevronUp");
    }

    [Fact]
    public void AppChevronIcons_StillRender()
    {
        var cut = RenderMenu(p => p
            .Add(x => x.DisplayIcons, true)
            .Add(x => x.IconCollapsed, "app-down")
            .Add(x => x.IconExpanded, "app-up"));

        cut.FindAll($"{TRIGGER} i.app-down").Should().HaveCount(1);

        cut.Find(TRIGGER).Click();

        cut.FindAll($"{TRIGGER} i.app-up").Should().HaveCount(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FocusOutline_IsOnTriggerButton(bool iconTrigger)
    {
        var cut = RenderMenu(p => p
            .Add(x => x.DisplayIcons, true)
            .Add(x => x.ShowIconAsTitle, iconTrigger)
            .Add(x => x.IconCss, "app-icon"));

        var trigger = cut.Find(TRIGGER);
        trigger.ClassList.Should().NotContain(["outline-none", "focus:outline-none", "focus:ring-0"]);

        var icons = trigger.QuerySelectorAll("i, svg");
        icons.Should().NotBeEmpty();
        icons.SelectMany(icon => icon.ClassList).Should().NotContain(cssClass => cssClass.StartsWith("focus:"));
    }

    [Fact]
    public void IconTrigger_IsNamedByTitle()
    {
        var cut = RenderMenu(p => p
            .Add(x => x.ShowIconAsTitle, true)
            .Add(x => x.IconCss, "app-icon"));

        cut.Find(TRIGGER).GetAttribute("aria-label").Should().Be("Actions");
        cut.Find($"{TRIGGER} i.app-icon").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Markup_UsesRoleTokensOnly(bool iconTrigger)
    {
        var cut = RenderMenu(p => p
            .Add(x => x.DisplayIcons, true)
            .Add(x => x.ShowIconAsTitle, iconTrigger));

        cut.Find(TRIGGER).Click();

        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
    }

    [Fact]
    public async Task OutsideClick_Closes_AndListensOnlyWhileOpen()
    {
        var cut = RenderMenu();

        JSInterop.Invocations[REGISTER_OUTSIDE_CLICK].Should().BeEmpty("a closed menu costs no interop");

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => JSInterop.Invocations[REGISTER_OUTSIDE_CLICK].Should().HaveCount(1));

        var popup = cut.FindComponent<MaviMenuPopup>();
        await cut.InvokeAsync(() => popup.Instance.HandleOutsideClick(ID));
        IsOpen(cut).Should().BeTrue("the click was inside the menu");

        var focusCalls = ElementReferenceNames.FocusCalls(JSInterop);
        await cut.InvokeAsync(() => popup.Instance.HandleOutsideClick("elsewhere"));

        IsOpen(cut).Should().BeFalse();
        ElementReferenceNames.FocusCalls(JSInterop).Should().Be(focusCalls, "focus stays where the user clicked");
        await cut.WaitForAssertionAsync(() => JSInterop.Invocations[UNREGISTER_OUTSIDE_CLICK].Should().HaveCount(1));
    }

    [Fact]
    public async Task KeyScript_AttachesWhenTheMenuOpens_AndIsDisposedOnDispose()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = RenderMenu();

        module.Invocations["initializeMenuKeys"].Should().BeEmpty("a menu nobody uses costs no interop");

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => module.Invocations["initializeMenuKeys"].Should().HaveCount(1));
        module.Invocations["initializeMenuKeys"][0].Arguments.Should().ContainSingle().Which.Should().BeOfType<ElementReference>();

        await Item(cut, "Copy").KeyDownAsync(Key.Escape);
        await cut.Find(TRIGGER).ClickAsync();
        module.Invocations["initializeMenuKeys"].Should().HaveCount(1, "the keys stay attached until the menu goes");
        module.Invocations["disposeMenuKeys"].Should().BeEmpty();

        await DisposeComponentsAsync();

        module.Invocations["disposeMenuKeys"].Should().HaveCount(1);
    }

    [Fact]
    public void KeyScript_AttachesWhenTheTriggerTakesFocus()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = RenderMenu();

        cut.Find(TRIGGER).Focus();

        cut.WaitForAssertion(() => module.Invocations["initializeMenuKeys"].Should().HaveCount(1));
        IsOpen(cut).Should().BeFalse();

        cut.Find(TRIGGER).Focus();
        module.Invocations["initializeMenuKeys"].Should().HaveCount(1);
    }

    // The script places the open menu from its button, so a scrolling container, such as a table's region, can't
    // clip it, and keeps it there while anything scrolls or the window resizes.
    [Fact]
    public async Task MenuScript_PlacesTheOpenMenu_AndReleasesItOnCloseAndDispose()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = RenderMenu(p => p.Add(x => x.DropDownHorizontalAlightment, ElementHorizontalAlignment.Right));

        module.Invocations["placeMenu"].Should().BeEmpty("a closed menu needs no placing");

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => module.Invocations["placeMenu"].Should().HaveCount(1));
        var arguments = module.Invocations["placeMenu"][0].Arguments;
        arguments.Should().HaveCount(2);
        arguments[0].Should().BeOfType<ElementReference>();
        arguments[1].Should().Be("right", "the menu lines up with the edge its alignment names");
        module.Invocations["releaseMenu"].Should().BeEmpty();

        await Item(cut, "Copy").KeyDownAsync(Key.Escape);
        await cut.WaitForAssertionAsync(() => module.Invocations["releaseMenu"].Should().HaveCount(1, "closing stops following scrolls and resizes"));

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => module.Invocations["placeMenu"].Should().HaveCount(2, "each opening is placed"));

        await DisposeComponentsAsync();

        module.Invocations["releaseMenu"].Should().HaveCount(2, "disposing an open menu stops following scrolls and resizes");
    }

    [Fact]
    public void MenuClosedWhileTheScriptPlacesIt_IsReleased()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var placing = module.SetupVoid("placeMenu", _ => true);
        var cut = RenderMenu();

        cut.Find(TRIGGER).Click();
        cut.WaitForAssertion(() => module.Invocations["placeMenu"].Should().HaveCount(1));
        Item(cut, "Copy").KeyDown(Key.Escape);
        IsOpen(cut).Should().BeFalse();

        placing.SetVoidResult();

        cut.WaitForAssertion(() => module.Invocations["releaseMenu"].Should().HaveCount(1, "the closed menu stops following scrolls"));
    }

    // On Blazor Server a menu can close and its component go while placeMenu is still on its way. Nothing may reach
    // the disposed module afterwards: the ObjectDisposedException would end the circuit.
    [Fact]
    public async Task DisposedAfterClosingWhileTheScriptPlacesTheMenu_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var completePlacement = module.Hold("placeMenu");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderMenu();

        await cut.Find(TRIGGER).ClickAsync();
        await Item(cut, "Copy").KeyDownAsync(Key.Escape);
        IsOpen(cut).Should().BeFalse();
        await DisposeComponentsAsync();
        module.IsDisposed.Should().BeTrue();

        await CompleteAfterDisposeAsync(completePlacement);

        module.CallsAfterDispose.Should().BeEmpty();
        Renderer.UnhandledException.IsCompleted.Should().BeFalse("an exception after disposal would end a Blazor Server circuit");
        module.Calls.Should().Equal(["placeMenu", "releaseMenu"], "closing the menu stopped it following its button");
    }

    [Fact]
    public async Task DisposedWhileOpenAndTheScriptPlacesTheMenu_ReleasesIt_AndAttachesNothingAfterwards()
    {
        var module = new DisposableJsModule();
        var completePlacement = module.Hold("placeMenu");
        var runtime = new ModuleJsRuntime(module);
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderMenu();

        await cut.Find(TRIGGER).ClickAsync();
        await DisposeComponentsAsync();

        module.Calls.Should().Equal(["placeMenu", "releaseMenu"], "disposal stops the menu following its button, even before it is placed");

        await CompleteAfterDisposeAsync(completePlacement);

        module.CallsAfterDispose.Should().BeEmpty("the keys are not attached to a disposed module");
        runtime.Calls.Should().NotContain(REGISTER_OUTSIDE_CLICK, "a disposed menu listens for no clicks");
        Renderer.UnhandledException.IsCompleted.Should().BeFalse();
    }

    // The script's cleanups find the menu by its element. Once the render batch that removes the menu reaches the
    // browser, a call finds nothing, so disposal sends them before it awaits anything: the window's scroll and resize
    // listeners must not stay behind, each forcing a layout read on every scroll.
    [Fact]
    public async Task DisposedWhileOpen_SendsTheElementCleanupsBeforeAwaitingAnything()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var release = module.SetupVoid("releaseMenu", _ => true);
        var keys = module.SetupVoid("disposeMenuKeys", _ => true);
        var outsideClick = JSInterop.SetupVoid(UNREGISTER_OUTSIDE_CLICK, _ => true);
        var cut = RenderMenu();

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => JSInterop.Invocations[REGISTER_OUTSIDE_CLICK].Should().HaveCount(1));
        module.Invocations["placeMenu"].Should().HaveCount(1);
        module.Invocations["initializeMenuKeys"].Should().HaveCount(1);

        var disposing = DisposeComponentsAsync();

        module.Invocations["releaseMenu"].Should().HaveCount(1, "the menu stops following its button before anything is awaited");
        module.Invocations["disposeMenuKeys"].Should().HaveCount(1);

        release.SetVoidResult();
        keys.SetVoidResult();
        outsideClick.SetVoidResult();
        await disposing;
        JSInterop.Invocations[UNREGISTER_OUTSIDE_CLICK].Should().HaveCount(1, "the page's click listener is keyed by id, so it can go last");
    }

    // On Blazor Server a call made while the client is away times out after a minute, and its task ends canceled. The
    // renderer ignores that on render and event paths, but out of DisposeAsync it ends the circuit the user is about
    // to reconnect to.
    [Fact]
    public async Task DisposedWhileTheClientIsAway_TimedOutCleanups_DoNotEndTheCircuit()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        module.SetupVoid("releaseMenu", _ => true).SetCanceled();
        module.SetupVoid("disposeMenuKeys", _ => true).SetCanceled();
        JSInterop.SetupVoid(UNREGISTER_OUTSIDE_CLICK, _ => true).SetCanceled();
        var cut = RenderMenu();

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => JSInterop.Invocations[REGISTER_OUTSIDE_CLICK].Should().HaveCount(1));
        module.Invocations["initializeMenuKeys"].Should().HaveCount(1);

        await DisposeComponentsAsync();

        Renderer.UnhandledException.IsCompleted.Should().BeFalse("a cancellation out of DisposeAsync would end a Blazor Server circuit");
        JSInterop.Invocations[UNREGISTER_OUTSIDE_CLICK].Should().HaveCount(1);
        module.Invocations["releaseMenu"].Should().HaveCount(1);
        module.Invocations["disposeMenuKeys"].Should().HaveCount(1, "a cleanup that times out doesn't keep the other from being sent");
    }

    [Fact]
    public void FailingScriptImport_MenuStillOpens_PlacedByItsClasses()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        Services.AddSingleton<IJSRuntime>(new ImportFailingJsRuntime());
        var cut = RenderMenu(p => p.Add(x => x.DropDownHorizontalAlightment, ElementHorizontalAlignment.Right));

        cut.Find(TRIGGER).Click();

        IsOpen(cut).Should().BeTrue();
        var menu = cut.Find(MENU);
        menu.ClassList.Should().Contain(["absolute", "top-full", "right-0"], "without the script the classes place the menu");
        menu.HasAttribute("style").Should().BeFalse("no coordinates come from .NET");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("clip"),
            "the warning says the menu may be clipped");
    }

    [Fact]
    public async Task FailingScriptImport_DownEnterAndEscapeStillWork_AndIsLogged()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderMenu();

        await cut.Find(TRIGGER).KeyDownAsync(Key.Down);
        await cut.WaitForAssertionAsync(() => runtime.ImportAttempts.Should().BeGreaterThanOrEqualTo(1));
        IsOpen(cut).Should().BeTrue("the keys work without the script");

        await Item(cut, "Copy").KeyDownAsync(Key.Down);
        await Item(cut, "Cut").KeyDownAsync(Key.Enter);
        await Item(cut, "Cut").ClickAsync();

        _clicked.Should().ContainSingle().Which.Key.Should().Be("cut");
        IsOpen(cut).Should().BeFalse();

        await cut.Find(TRIGGER).KeyDownAsync(Key.Down);
        IsOpen(cut).Should().BeTrue();
        await Item(cut, "Copy").KeyDownAsync(Key.Escape);
        IsOpen(cut).Should().BeFalse();

        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("menu"));

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    [Fact]
    public async Task FailingKeyScript_IsLogged_AndRetriedOnTheNextOpen()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(MENU_MODULE);
        module.SetupVoid("initializeMenuKeys", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderMenu();

        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => module.Invocations["initializeMenuKeys"].Should().HaveCount(1));

        await Item(cut, "Copy").KeyDownAsync(Key.Down);
        _references.LastFocused(JSInterop).Should().Be("Cut", "the keys work without the script");
        module.Invocations["initializeMenuKeys"].Should().HaveCount(1, "it tries once per opening");

        await Item(cut, "Cut").KeyDownAsync(Key.Tab);
        await cut.Find(TRIGGER).ClickAsync();
        await cut.WaitForAssertionAsync(() => module.Invocations["initializeMenuKeys"].Should().HaveCount(2, "a failure is not remembered"));
        logs.Entries.Count(entry => entry.Level == LogLevel.Warning).Should().BeGreaterThanOrEqualTo(2);

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
        module.Invocations["disposeMenuKeys"].Should().BeEmpty("nothing was attached");
    }

    private IRenderedComponent<MaviDropDownMenu> RenderMenu(
        Action<ComponentParameterCollectionBuilder<MaviDropDownMenu>>? configure = null,
        MenuItem[]? items = null)
    {
        var cut = Render<MaviDropDownMenu>(p =>
        {
            p.Add(x => x.Id, ID)
                .Add(x => x.Title, "Actions")
                .Add(x => x.MenuItems, items ?? _items)
                .Add(x => x.ItemClicked, item => _clicked.Add(item));
            configure?.Invoke(p);
        });
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    // Completes a held script call on the renderer's dispatcher, and lets the component's continuation run.
    private async Task CompleteAfterDisposeAsync(Action complete)
    {
        await Renderer.Dispatcher.InvokeAsync(complete);
        await Renderer.Dispatcher.InvokeAsync(() => { });
    }

    private IRenderedComponent<MaviDropDownMenu> Open()
    {
        var cut = RenderMenu();
        cut.Find(TRIGGER).Click();
        return cut;
    }

    [Fact]
    public void HiddenItem_IsNotShown_AndTheNextOneIsStillTheOneChosen()
    {
        _items[1].Hidden = true;
        var cut = RenderMenu();
        cut.Find(TRIGGER).Click();

        cut.FindAll($"{MENU} [role=menuitem]").Select(item => item.TextContent.Trim()).Should().Equal("Copy", "Paste", "Help");

        cut.Find(TRIGGER).KeyDown(Key.Down);
        _references.LastFocused(JSInterop).Should().Be("Paste", "the keys move over the items the menu shows");

        _items[1].Hidden = false;
        _items[0].Hidden = true;
        cut.Render(p => p.Add(x => x.MenuItems, _items));
        Item(cut, "Cut").Click();

        _clicked.Should().ContainSingle().Which.Should().BeSameAs(_items[1]);
    }

    // There is nothing to open: an open menu without items would be an empty box.
    [Fact]
    public void EveryItemHidden_TheMenuDoesNotOpen()
    {
        foreach (var item in _items)
            item.Hidden = true;
        var cut = RenderMenu();

        cut.Find(TRIGGER).Click();
        cut.Find(TRIGGER).KeyDown(Key.Down);
        cut.Find(TRIGGER).KeyDown(Key.Up);

        cut.Find(TRIGGER).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll(MENU).Should().BeEmpty();
    }

    [Fact]
    public void EveryItemHiddenWhileOpen_TheMenuCloses()
    {
        var cut = RenderMenu();
        cut.Find(TRIGGER).Click();

        foreach (var item in _items)
            item.Hidden = true;
        cut.Render(p => p.Add(x => x.MenuItems, _items));

        cut.Find(TRIGGER).GetAttribute("aria-expanded").Should().Be("false");
        cut.Find(TRIGGER).HasAttribute("disabled").Should().BeTrue();
        cut.FindAll(MENU).Should().BeEmpty();
    }

    // With nothing to open, the button says so.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingToShow_TheButtonIsDisabled_UntilAnItemArrives(bool iconButton)
    {
        MenuItem[] hidden = [new() { Title = "Gone", Hidden = true }];
        var cut = Render<MaviDropDownMenu>(p => p.Add(x => x.Id, ID).Add(x => x.Title, "Actions").Add(x => x.ShowIconAsTitle, iconButton).Add(x => x.MenuItems, []));

        cut.Find(TRIGGER).HasAttribute("disabled").Should().BeTrue();

        cut.Render(p => p.Add(x => x.MenuItems, hidden));

        cut.Find(TRIGGER).HasAttribute("disabled").Should().BeTrue("a hidden item is nothing to show");

        cut.Render(p => p.Add(x => x.MenuItems, [.. hidden, new() { Title = "Copy" }]));

        cut.Find(TRIGGER).HasAttribute("disabled").Should().BeFalse();
    }

    // The look of the library's disabled buttons. The round button's hover and press would still move it.
    [Fact]
    public void DisabledButton_LooksDisabled()
    {
        var cut = Render<MaviDropDownMenu>(p => p.Add(x => x.Id, ID).Add(x => x.Title, "Actions").Add(x => x.ShowIconAsTitle, true).Add(x => x.MenuItems, []));

        string[] classes = ["disabled:opacity-40", "disabled:cursor-not-allowed", "disabled:hover:bg-(--theme-default-two)", "disabled:active:scale-100"];
        cut.Find(TRIGGER).ClassList.Should().Contain(classes);
        var css = LibraryStylesheet.Minified();
        foreach (var className in classes)
            css.Should().Contain(LibraryStylesheet.ClassSelector(className), className);
    }

    public static TheoryData<ElementSize, ElementVariant> IconButtonLooks()
    {
        var looks = new TheoryData<ElementSize, ElementVariant>();
        foreach (var size in Enum.GetValues<ElementSize>())
        foreach (var variant in Enum.GetValues<ElementVariant>())
            looks.Add(size, variant);
        return looks;
    }

    // The round button can sit in a row of icon buttons, such as a table row's actions, and look like one of them.
    [Theory]
    [MemberData(nameof(IconButtonLooks))]
    public void IconTrigger_WithASizeAndAVariant_LooksLikeAnIconButton(ElementSize size, ElementVariant variant)
    {
        var iconButton = Render<MaviButtonIcon>(p => p
            .Add(x => x.ElementSize, size)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Primary)).Find("button");

        var trigger = RenderMenu(p => p
            .Add(x => x.ShowIconAsTitle, true)
            .Add(x => x.ElementSize, size)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Primary)).Find(TRIGGER);

        EnabledClasses(trigger).Should().BeEquivalentTo(iconButton.ClassList);
    }

    [Fact]
    public void IconTrigger_ByDefault_IsTheGreyCircle()
    {
        var trigger = RenderMenu(p => p.Add(x => x.ShowIconAsTitle, true)).Find(TRIGGER);

        EnabledClasses(trigger).Should().BeEquivalentTo(
            "inline-flex", "h-9", "w-9", "items-center", "justify-center", "rounded-full", "cursor-pointer",
            "bg-(--theme-default-two)", "text-(--theme-default-nine)", "transition-colors", "duration-150",
            "hover:bg-(--theme-default-three)", "active:scale-95");
    }

    // An icon font's glyph in a plain <i> stands on the text's baseline, above the circle's centre.
    [Fact]
    public void IconTrigger_CentresItsIcon()
    {
        var cut = RenderMenu(p => p.Add(x => x.ShowIconAsTitle, true).Add(x => x.IconCss, "app-icon"));

        cut.Find($"{TRIGGER} > i").ClassList.Should().Contain(["app-icon", "inline-flex", "items-center", "justify-center"]);
    }

    // Each of the two changes only what it names.
    [Fact]
    public void IconTrigger_WithOnlyASizeOrAVariant_KeepsTheRest()
    {
        var sized = RenderMenu(p => p.Add(x => x.ShowIconAsTitle, true).Add(x => x.ElementSize, ElementSize.Small)).Find(TRIGGER);
        sized.ClassList.Should().Contain(["w-8", "h-8", "bg-(--theme-default-two)"]).And.NotContain(["w-9", "h-9"]);

        var plain = RenderMenu(p => p.Add(x => x.ShowIconAsTitle, true).Add(x => x.ElementVariant, ElementVariant.Text)).Find(TRIGGER);
        plain.ClassList.Should().Contain(["w-9", "h-9", "bg-transparent"]).And.NotContain("bg-(--theme-default-two)");
    }

    [Theory]
    [InlineData(ElementVariant.Filled)]
    [InlineData(ElementVariant.Outlined)]
    [InlineData(ElementVariant.Text)]
    public void DisabledIconTrigger_WithAVariant_DoesNotReactToThePointer(ElementVariant variant)
    {
        var trigger = RenderMenu(p => p.Add(x => x.ShowIconAsTitle, true).Add(x => x.ElementVariant, variant), items: []).Find(TRIGGER);

        trigger.HasAttribute("disabled").Should().BeTrue();
        trigger.ClassList.Should().Contain(["disabled:opacity-40", "disabled:cursor-not-allowed"])
            .And.NotContain(cssClass => cssClass.StartsWith("hover:"));
    }

    [Fact]
    public void TextTrigger_HasNoSizeOrVariant()
    {
        var unset = RenderMenu().Find(TRIGGER).ClassName;

        var set = RenderMenu(p => p
            .Add(x => x.ElementSize, ElementSize.Large)
            .Add(x => x.ElementVariant, ElementVariant.Outlined)
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Primary)).Find(TRIGGER).ClassName;

        set.Should().Be(unset);
    }

    // The button's classes without those that apply only while it is disabled.
    private static IEnumerable<string> EnabledClasses(IElement button) =>
        button.ClassList.Where(cssClass => !cssClass.StartsWith("disabled:"));

    private IRenderedComponent<MaviDropDownMenu> OpenDecorated()
    {
        var cut = RenderMenu(items:
        [
            new() { Title = "Inbox", Icon = "lni lni-envelope-1", BadgeText = "3", BadgeColor = ThemeColorScheme.Alert },
            new() { Title = "Archive" },
            new() { Title = "Help", Icon = "lni lni-question-mark-circle", Selected = true, NavigateTo = "/help" }
        ]);
        cut.Find(TRIGGER).Click();
        return cut;
    }

    private static IElement Titled(IRenderedComponent<MaviDropDownMenu> cut, string title) =>
        cut.Find($"{MENU} [role=menuitem][title='{title}']");

    [Fact]
    public void ItemsIconAndBadge_AreInTheOpenMenu()
    {
        var cut = OpenDecorated();

        var inbox = Titled(cut, "Inbox");
        inbox.QuerySelector("i")!.ClassList.Should().Contain(["lni", "lni-envelope-1"]);
        inbox.QuerySelector("i")!.GetAttribute("aria-hidden").Should().Be("true");
        inbox.TextContent.Should().Contain("Inbox").And.Contain("3");
        var set = ThemeRoleClasses.For(ThemeColorScheme.Alert);
        inbox.QuerySelectorAll("span").Single(span => span.TextContent == "3").ClassName.Should().Contain(set.Tonal).And.Contain(set.OnTonal);
        Titled(cut, "Help").QuerySelector("i")!.ClassList.Should().Contain("lni-question-mark-circle");
        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
    }

    // Icons keep the titles in one column.
    [Fact]
    public void ItemWithoutAnIcon_KeepsTheIconsSpace()
    {
        var cut = OpenDecorated();

        var archive = Titled(cut, "Archive");
        archive.Children.Should().HaveCount(2, "the empty icon box and the title");
        archive.QuerySelector("i").Should().BeNull();
    }

    [Fact]
    public void SelectedItem_IsMarkedForAssistiveTechnology_AndVisibly()
    {
        var cut = OpenDecorated();

        var help = Titled(cut, "Help");
        help.GetAttribute("aria-current").Should().Be("true");
        help.ClassList.Should().Contain("font-semibold");
        Titled(cut, "Inbox").HasAttribute("aria-current").Should().BeFalse();
        Titled(cut, "Inbox").ClassList.Should().NotContain("font-semibold");
    }

    // The letters and the chosen item follow the titles, not the badges.
    [Fact]
    public void ItemWithABadge_IsChosenAsBefore()
    {
        var cut = OpenDecorated();

        Titled(cut, "Inbox").Click();

        _clicked.Should().ContainSingle().Which.Title.Should().Be("Inbox");
    }

    [Fact]
    public void PlainItems_ShowOnlyTheirText()
    {
        var cut = Open();

        cut.FindAll($"{MENU} [role=menuitem]").Should().OnlyContain(item => item.Children.Length == 0 && item.ClassList.Contains("block"));
    }

    private static bool IsOpen(IRenderedComponent<MaviDropDownMenu> cut) =>
        cut.Find(TRIGGER).GetAttribute("aria-expanded") == "true" && cut.FindAll(MENU).Count == 1;

    private static IElement Item(IRenderedComponent<MaviDropDownMenu> cut, string text) =>
        cut.FindAll($"{MENU} [role=menuitem]").Single(item => item.TextContent.Trim() == text);
}
