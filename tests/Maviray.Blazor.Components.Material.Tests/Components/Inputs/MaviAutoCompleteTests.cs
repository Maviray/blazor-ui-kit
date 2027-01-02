using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

public class MaviAutoCompleteTests : ComponentTestBase
{
    private const string ID = "fruit";
    private const string MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";
    private const int DEBOUNCE = 300;

    private static readonly string[] Fruits = ["Apple", "Apricot", "Avocado"];

    private readonly Dictionary<string, TaskCompletionSource<IEnumerable<string>>> _pendingSearches = new();
    private readonly FakeTimeProvider _time = new();
    private readonly List<string> _searches = [];
    private readonly List<string> _selected = [];
    private int _resets;
    private string? _value;
    private readonly Fruit _fruit = new("Apple");

    public MaviAutoCompleteTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public async Task SlowEarlierSearch_DoesNotOverwriteNewerResults()
    {
        var cut = RenderAutoComplete(ControlledSearch);

        var firstSearch = cut.Find("input").InputAsync(new() { Value = "a" });
        var secondSearch = cut.Find("input").InputAsync(new() { Value = "ab" });

        // The newer search answers first, then the older one arrives late.
        _pendingSearches["ab"].SetResult(["ab-result"]);
        await secondSearch;
        _pendingSearches["a"].SetResult(["a-result"]);
        await firstSearch;

        await cut.WaitForAssertionAsync(() =>
            cut.FindAll("[role=option]").Select(o => o.TextContent.Trim()).Should().Equal("ab-result"));
    }

    [Fact]
    public async Task OpeningResults_DoesNotEvaluateScript()
    {
        var cut = RenderAutoComplete(_ => Task.FromResult<IEnumerable<string>>(["apple"]));

        await cut.Find("input").InputAsync(new() { Value = "a" });

        await cut.WaitForAssertionAsync(() => cut.FindAll("[role=option]").Should().HaveCount(1));
        JSInterop.Invocations.Identifiers.Should().NotContain("eval");

        // Width now comes from CSS: the list spans its positioned container.
        cut.Find("[role=listbox]").ClassList.Should().Contain(["left-0", "right-0"]);
    }

    [Fact]
    public async Task Input_IsCombobox()
    {
        var cut = RenderFruit(p => p.Add(x => x.Label, "Fruit"));

        var input = Input(cut);
        input.GetAttribute("role").Should().Be("combobox");
        input.GetAttribute("aria-autocomplete").Should().Be("list");
        input.GetAttribute("aria-expanded").Should().Be("false");
        input.GetAttribute("aria-controls").Should().Be($"{ID}-listbox");
        input.GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
        input.HasAttribute("aria-label").Should().BeFalse();
        input.HasAttribute("aria-activedescendant").Should().BeFalse();
        cut.Find($"#{ID}-label").GetAttribute("for").Should().Be(ID);

        await Type(cut, "a");

        Input(cut).GetAttribute("aria-expanded").Should().Be("true");
        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-0");
        var listbox = cut.Find($"#{ID}-listbox");
        listbox.GetAttribute("role").Should().Be("listbox");
        listbox.GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
        cut.FindAll("[role=option]").Select(o => o.Id).Should().Equal($"{ID}-option-0", $"{ID}-option-1", $"{ID}-option-2");
    }

    // An app can give a field a fuller name than its visible label, such as "Row 2, Fruit" in a table. The label's
    // aria-labelledby would outrank an aria-label, so only the app's name is left, on the input and its list.
    [Theory]
    [InlineData("aria-label", "Row 2, Fruit")]
    [InlineData("aria-labelledby", "row-2-heading")]
    public async Task AppName_NamesInputAndListbox(string attribute, string value)
    {
        var cut = RenderFruit(p => p.Add(x => x.Label, "Fruit").AddUnmatched(attribute, value));

        await Type(cut, "a");

        Naming(Input(cut)).Should().Equal($"{attribute}={value}");
        Naming(cut.Find($"#{ID}-listbox")).Should().Equal($"{attribute}={value}");
    }

    [Fact]
    public async Task ArrowDown_MovesActiveOption()
    {
        var cut = RenderFruit();
        await Type(cut, "a");

        await Input(cut).KeyDownAsync(Key.Down);
        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-1");
        cut.FindAll("[role=option]")[1].GetAttribute("aria-selected").Should().Be("true");

        await Input(cut).KeyDownAsync(Key.Down);
        await Input(cut).KeyDownAsync(Key.Down);
        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-2", "the arrows stop at the last option");

        await Input(cut).KeyDownAsync(Key.Up);
        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-1");
    }

    [Fact]
    public async Task Enter_SelectsActiveOption()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Down);

        await Input(cut).KeyDownAsync(Key.Enter);

        _selected.Should().Equal("Apricot");
        _value.Should().Be("Apricot");
        Input(cut).GetAttribute("value").Should().Be("Apricot");
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        Input(cut).HasAttribute("aria-activedescendant").Should().BeFalse();
    }

    [Fact]
    public async Task Escape_ClosesThenClears()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Enter);
        _value.Should().Be("Apple");
        await Type(cut, "ap");

        await Input(cut).KeyDownAsync(Key.Escape);

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        Input(cut).GetAttribute("value").Should().Be("ap", "the first Escape only closes the list");
        _resets.Should().Be(0);

        await Input(cut).KeyDownAsync(Key.Escape);

        Input(cut).GetAttribute("value").Should().BeEmpty();
        _resets.Should().Be(1, "Escape on a closed list does what the Clear button does");
        _value.Should().BeNull();
    }

    [Fact]
    public async Task Escape_OnClosedListWithoutValue_ClearsText()
    {
        var cut = RenderFruit();
        await Type(cut, "  ");
        await Input(cut).KeyDownAsync(Key.Escape);
        Input(cut).GetAttribute("value").Should().Be("  ");

        await Input(cut).KeyDownAsync(Key.Escape);

        Input(cut).GetAttribute("value").Should().BeEmpty();
        _resets.Should().Be(0, "blank text is not a value");
    }

    [Fact]
    public async Task Tab_ClosesWithoutChange()
    {
        var cut = RenderFruit();
        await Type(cut, "a");

        await Input(cut).KeyDownAsync(Key.Tab);

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _selected.Should().BeEmpty();
        Input(cut).GetAttribute("value").Should().Be("a");
    }

    [Fact]
    public async Task ArrowDown_ReopensAClosedList_AltArrowDownOpensWithoutAnActiveOption()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Escape);

        await Input(cut).KeyDownAsync(Key.Down);

        Input(cut).GetAttribute("aria-expanded").Should().Be("true");
        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-0");

        await Input(cut).KeyDownAsync(Key.Escape);
        await Input(cut).KeyDownAsync(Key.Alt + Key.Down);

        Input(cut).GetAttribute("aria-expanded").Should().Be("true");
        Input(cut).HasAttribute("aria-activedescendant").Should().BeFalse();
    }

    // The outline is the keyboard's focus indicator. Results make their first match active without a key moving it,
    // so the match shows the background alone and no outline runs alongside the popup's border.
    [Fact]
    public async Task SearchResults_ActiveOptionHasNoOutline()
    {
        var cut = RenderFruit();

        await Type(cut, "a");

        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-0");
        cut.Find($"#{ID}-option-0").ClassList.Should().Contain("bg-(--theme-primary-tonal)");
        cut.FindAll("[role=option]").Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));
    }

    // An arrow puts the keyboard in the list, so the outline shows, also when the arrow stops at the first option.
    [Theory]
    [InlineData("ArrowDown", 1)]
    [InlineData("ArrowUp", 0)]
    public async Task ArrowKey_ShowsOutline(string key, int activeIndex)
    {
        var cut = RenderFruit();
        await Type(cut, "a");

        await Input(cut).KeyDownAsync(new KeyboardEventArgs { Key = key });

        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-{activeIndex}");
        cut.Find($"#{ID}-option-{activeIndex}").ClassList.Should().Contain(["outline-2", "-outline-offset-2", "outline-current"]);
    }

    // Hovering makes an option active by the mouse, so the outline the keys showed goes.
    [Fact]
    public async Task Hover_AfterArrowKey_HasNoOutline()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Down);

        await cut.Find($"#{ID}-option-2").TriggerEventAsync("onmouseenter", new MouseEventArgs());

        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-2");
        cut.FindAll("[role=option]").Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));
    }

    // New results start over: their first match is active without a key moving it.
    [Fact]
    public async Task NewResults_AfterArrowKey_HaveNoOutline()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Down);

        await Type(cut, "ap");

        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-0");
        cut.FindAll("[role=option]").Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));
    }

    // An arrow that reopens a closed list puts the keyboard in it.
    [Fact]
    public async Task ArrowDown_ReopeningTheList_ShowsOutline()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Escape);

        await Input(cut).KeyDownAsync(Key.Down);

        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-0");
        cut.Find($"#{ID}-option-0").ClassList.Should().Contain("outline-2");
    }

    [Fact]
    public async Task ArrowDown_DoesNothingWithoutSearchResults()
    {
        var cut = RenderFruit();

        await Input(cut).KeyDownAsync(Key.Down);

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task HomeAndEnd_StayWithTheCaret()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Down);

        await Input(cut).KeyDownAsync(Key.End);
        await Input(cut).KeyDownAsync(Key.Home);

        Input(cut).GetAttribute("aria-activedescendant").Should().Be($"{ID}-option-1");
    }

    [Fact]
    public async Task Enter_OnClosedListWithText_SearchesImmediately()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Escape);

        await Input(cut).KeyDownAsync(Key.Enter);

        await cut.WaitForAssertionAsync(() => Input(cut).GetAttribute("aria-expanded").Should().Be("true"));
    }

    [Theory]
    [InlineData("a", "3 results")]
    [InlineData("app", "1 result")]
    [InlineData("zzz", "No results")]
    public async Task Status_AnnouncesResultCount(string typed, string expected)
    {
        var cut = RenderFruit();
        var status = cut.Find("[role=status]");
        status.GetAttribute("aria-live").Should().Be("polite");
        status.ClassList.Should().Contain("sr-only");
        status.TextContent.Trim().Should().BeEmpty("nothing has been searched yet");

        await Type(cut, typed);

        cut.Find("[role=status]").TextContent.Trim().Should().Be(expected);
        cut.Find($"#{ID}-listbox").QuerySelector("[role=status]").Should().BeNull("the region sits outside the popup");

        await Type(cut, "");

        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty("clearing the text empties the region");
    }

    [Fact]
    public async Task Button_HasRealLabel()
    {
        var cut = RenderFruit();
        cut.Find("button").GetAttribute("aria-label").Should().Be("Search");

        await Type(cut, "a");
        cut.Find("button").GetAttribute("aria-label").Should().Be("Clear");

        cut.Markup.Should().NotContain("Action");

        await Type(cut, "");
        cut.Find("button").GetAttribute("aria-label").Should().Be("Search");
    }

    [Fact]
    public async Task Button_KeepsTheLabelTheAppSet()
    {
        var cut = RenderFruit(p => p.Add(x => x.ButtonLabel, "Find fruit"));

        cut.Find("button").GetAttribute("aria-label").Should().Be("Find fruit");
        await Type(cut, "a");
        cut.Find("button").GetAttribute("aria-label").Should().Be("Find fruit");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task DisabledOrReadonly_IgnoresKeys(bool disabled, bool readOnly)
    {
        var cut = RenderFruit(p => p.Add(x => x.Disabled, disabled).Add(x => x.Readonly, readOnly));

        foreach (var key in new[] { Key.Down, Key.Up, Key.Enter, Key.Escape, Key.Tab })
        {
            await Input(cut).KeyDownAsync(key);
        }

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _selected.Should().BeEmpty();
        _resets.Should().Be(0);
    }

    [Fact]
    public async Task Disabled_IgnoresKeys()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        cut.Render(p => p.Add(x => x.Disabled, true));

        await Input(cut).KeyDownAsync(Key.Down);
        await Input(cut).KeyDownAsync(Key.Enter);

        _selected.Should().BeEmpty();
    }

    [Fact]
    public async Task EmptyResults_ShowANonOptionRow()
    {
        var cut = RenderFruit();

        await Type(cut, "zzz");

        Input(cut).GetAttribute("aria-expanded").Should().Be("true");
        cut.FindAll("[role=option]").Should().BeEmpty();
        Input(cut).HasAttribute("aria-activedescendant").Should().BeFalse();
        var row = cut.Find($"#{ID}-listbox").TextContent.Trim();
        row.Should().Be("No results");

        await Input(cut).KeyDownAsync(Key.Down);
        await Input(cut).KeyDownAsync(Key.Enter);
        _selected.Should().BeEmpty();
        _value.Should().BeNull();
    }

    [Fact]
    public async Task EmptyText_CanBeChanged()
    {
        var cut = RenderFruit(p => p.Add(x => x.EmptyText, "Nothing found"));

        await Type(cut, "zzz");

        cut.Find($"#{ID}-listbox").TextContent.Trim().Should().Be("Nothing found");
    }

    [Fact]
    public async Task Popup_UsesRoleTokensOnly()
    {
        var cut = RenderFruit();
        await Type(cut, "a");

        var listbox = cut.Find($"#{ID}-listbox").OuterHtml;

        listbox.Should().Contain("bg-(--color-white)").And.NotMatchRegex(@"\b(bg-white|gray-\d+)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(listbox);
    }

    [Fact]
    public async Task ActiveOption_ScrollsIntoViewAfterKeyNavigation()
    {
        var module = JSInterop.SetupModule(MODULE);
        module.Mode = JSRuntimeMode.Loose;
        var cut = RenderFruit();
        await Type(cut, "a");

        await Input(cut).KeyDownAsync(Key.Down);

        await cut.WaitForAssertionAsync(() => module.Invocations["scrollActiveOption"].Should().NotBeEmpty());
    }

    [Fact]
    public async Task FailingScriptImport_DoesNotBreakTypingOrSelecting()
    {
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderFruit();

        await Input(cut).FocusAsync(new());
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Down);
        await Input(cut).KeyDownAsync(Key.Enter);

        await cut.WaitForAssertionAsync(() => runtime.ImportAttempts.Should().BeGreaterThanOrEqualTo(2, "the focus and the scroll each import, as a failed import is not kept"));
        _selected.Should().Equal("Apricot");
        Input(cut).GetAttribute("value").Should().Be("Apricot");

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    // Enter on a highlighted option would also submit an enclosing form, and Escape on an open list would reach an
    // enclosing dialog. Blazor can't cancel one key, so a small listener on the input cancels just those two.
    [Fact]
    public async Task Focus_AttachesTheInputKeyScriptOnce_AndDisposeRemovesIt()
    {
        var module = JSInterop.SetupModule(MODULE);
        module.Mode = JSRuntimeMode.Loose;
        var cut = RenderFruit();

        module.Invocations["initializeAutocompleteInput"].Should().BeEmpty("a field nobody focuses costs no interop");

        await Input(cut).FocusAsync(new());
        await Input(cut).BlurAsync();
        await Input(cut).FocusAsync(new());

        await cut.WaitForAssertionAsync(() => module.Invocations["initializeAutocompleteInput"].Should().HaveCount(1));
        module.Invocations["initializeAutocompleteInput"][0].Arguments.Should().ContainSingle().Which.Should().BeOfType<ElementReference>();

        await DisposeComponentsAsync();

        module.Invocations["disposeAutocompleteInput"].Should().HaveCount(1);
    }

    [Fact]
    public async Task FailingInputKeyScript_IsLogged_RetriedOnTheNextFocus_AndKeysStillWork()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var module = JSInterop.SetupModule(MODULE);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("initializeAutocompleteInput", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderFruit();

        await Input(cut).FocusAsync(new());
        await Input(cut).BlurAsync();
        await Input(cut).FocusAsync(new());

        module.Invocations["initializeAutocompleteInput"].Should().HaveCount(2, "a failure is not remembered");
        logs.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Message.Contains(ID));

        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Down);
        await Input(cut).KeyDownAsync(Key.Enter);
        _selected.Should().Equal("Apricot");

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Disabled_Focus_AttachesNoKeyScript()
    {
        var module = JSInterop.SetupModule(MODULE);
        module.Mode = JSRuntimeMode.Loose;
        var cut = RenderFruit(p => p.Add(x => x.Disabled, true));

        await Input(cut).FocusAsync(new());

        module.Invocations["initializeAutocompleteInput"].Should().BeEmpty();
    }

    // A search waits DebounceDelay after the last keystroke, then runs. Once the text is cleared, the list closes, an
    // option is selected or the field turns disabled, that search belongs to text that is gone: it must not open the list.
    [Fact]
    public async Task PendingSearch_TextDeletedBeforeTheDelayEnds_NeverRuns()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);

        var typing = Type(cut, "a");
        await Type(cut, "");
        await ElapseDebounce(typing);

        _searches.Should().BeEmpty("the text was deleted before the delay ended");
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task PendingSearch_Escape_DoesNotReopenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);
        await ElapseDebounce(Type(cut, "a"));
        Input(cut).GetAttribute("aria-expanded").Should().Be("true");

        var typing = Type(cut, "ap");
        await Input(cut).KeyDownAsync(Key.Escape);
        await Input(cut).KeyDownAsync(Key.Escape);
        await ElapseDebounce(typing);

        _resets.Should().Be(1, "the second Escape cleared the field");
        Input(cut).GetAttribute("value").Should().BeEmpty();
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().Equal("a");
        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task PendingSearch_ClearButton_DoesNotReopenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);

        var typing = Type(cut, "a");
        await cut.Find("button").ClickAsync(new());
        await ElapseDebounce(typing);

        _resets.Should().Be(1);
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().BeEmpty();
    }

    [Fact]
    public async Task PendingSearch_Tab_DoesNotOpenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);

        var typing = Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Tab);
        await ElapseDebounce(typing);

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        Input(cut).GetAttribute("value").Should().Be("a", "Tab changes nothing");
        _searches.Should().BeEmpty();
        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task PendingSearch_Blur_DoesNotOpenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);

        var typing = Type(cut, "a");
        var blurring = Input(cut).BlurAsync(new());
        await ElapseDebounce(typing);
        await blurring;

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().BeEmpty("focus left before the delay ended");
        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task PendingSearch_EnterOnTheActiveOption_DoesNotReopenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);
        await ElapseDebounce(Type(cut, "a"));

        var typing = Type(cut, "ap");
        await Input(cut).KeyDownAsync(Key.Enter);
        await ElapseDebounce(typing);

        _selected.Should().Equal("Apple");
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().Equal("a");
    }

    [Fact]
    public async Task PendingSearch_SetSelection_DoesNotOpenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);

        var typing = Type(cut, "a");
        await cut.InvokeAsync(() => cut.Instance.SetSelection("Avocado"));
        await ElapseDebounce(typing);

        Input(cut).GetAttribute("value").Should().Be("Avocado");
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().BeEmpty();
    }

    [Fact]
    public async Task PendingSearch_FieldTurnsDisabled_DoesNotOpenTheList()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);

        var typing = Type(cut, "a");
        cut.Render(p => p.Add(x => x.Disabled, true));
        await ElapseDebounce(typing);

        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().BeEmpty();
    }

    [Fact]
    public async Task Readonly_WithAValue_HasNoClearButton_AndTheEndButtonKeepsTheValue()
    {
        _value = "Apple";
        var cut = RenderFruit(p => p.Add(x => x.Readonly, true));
        cut.Find("button").GetAttribute("aria-label").Should().Be("Search");

        await cut.Find("button").ClickAsync(new());

        _value.Should().Be("Apple");
        Input(cut).GetAttribute("value").Should().Be("Apple");
        _resets.Should().Be(0);
    }

    [Fact]
    public void ValueSetByTheParent_UpdatesTheText()
    {
        _value = "Apple";
        var cut = RenderFruit();

        cut.Render(p => p.Add(x => x.Value, "Avocado"));
        Input(cut).GetAttribute("value").Should().Be("Avocado");
        cut.Instance.GetSelectedItem().Should().Be("Avocado");

        cut.Render(p => p.Add(x => x.Value, null));
        Input(cut).GetAttribute("value").Should().BeEmpty();
        cut.Instance.GetSelectedItem().Should().BeNull();
    }

    [Fact]
    public async Task ValueSetByTheParent_WhileTheListIsOpen_ClosesItAndDropsThePendingSearch()
    {
        var cut = RenderFruit(debounceDelay: DEBOUNCE);
        await ElapseDebounce(Type(cut, "a"));
        var typing = Type(cut, "ap");

        cut.Render(p => p.Add(x => x.Value, "Avocado"));
        await ElapseDebounce(typing);

        Input(cut).GetAttribute("value").Should().Be("Avocado");
        Input(cut).GetAttribute("aria-expanded").Should().Be("false");
        _searches.Should().Equal("a");
        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task ClearOnSelect_TextStaysEmptyWhenTheParentRenders()
    {
        var cut = RenderFruit(p => p.Add(x => x.ClearOnSelect, true));
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Enter);

        cut.Render(p => p.Add(x => x.Value, _value));

        _value.Should().Be("Apple");
        Input(cut).GetAttribute("value").Should().BeEmpty();
        cut.Instance.GetSelectedItem().Should().Be("Apple");
    }

    [Fact]
    public async Task DeletedText_IsNotBroughtBackWhenTheParentRenders()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await Type(cut, "");

        cut.Render(p => p.Add(x => x.Value, _value));

        Input(cut).GetAttribute("value").Should().BeEmpty();
    }

    [Fact]
    public async Task EqualTextObjectOnEachParentRender_DoesNotOverwriteTypedText()
    {
        var cut = Render<MaviAutoComplete<Fruit>>(p => p
            .Add(x => x.Id, ID)
            .Add(x => x.Value, new("Apple"))
            .Add(x => x.ValueExpression, () => _fruit)
            .Add(x => x.ItemTextSelector, fruit => fruit.Name)
            .Add(x => x.OnSearch, _ => Task.FromResult<IEnumerable<Fruit>>([]))
            .Add(x => x.DebounceDelay, 0));

        // Untouched, the field takes the newer instance.
        var reloaded = new Fruit("Apple");
        cut.Render(p => p.Add(x => x.Value, reloaded));
        cut.Instance.GetSelectedItem().Should().BeSameAs(reloaded);

        await cut.Find("input").InputAsync(new() { Value = "Appl" });
        cut.Render(p => p.Add(x => x.Value, new("Apple")));

        cut.Find("input").GetAttribute("value").Should().Be("Appl");
        cut.Instance.GetSelectedItem().Should().BeNull("the typed text picks no item");
    }

    [Fact]
    public async Task SetSelection_DisplayTextStays_WhenTheParentThenPassesThatItem()
    {
        var cut = RenderFruit();
        await cut.InvokeAsync(() => cut.Instance.SetSelection("Apple", "Apple (stored)"));

        cut.Render(p => p.Add(x => x.Value, "Apple"));

        Input(cut).GetAttribute("value").Should().Be("Apple (stored)");
    }

    [Fact]
    public async Task Reset_StaysEmptyWhenTheParentRenders_AndTakesALaterValue()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await cut.InvokeAsync(cut.Instance.Reset);
        cut.Render(p => p.Add(x => x.Value, _value));
        Input(cut).GetAttribute("value").Should().BeEmpty();

        cut.Render(p => p.Add(x => x.Value, "Apple"));

        Input(cut).GetAttribute("value").Should().Be("Apple");
    }

    [Fact]
    public async Task DeletingTheText_BindsNull_AndValidatesOnce()
    {
        var model = new Basket { Choice = "Apple" };
        var editContext = new EditContext(model);
        editContext.EnableDataAnnotationsValidation(Services);
        var notifications = 0;
        editContext.OnFieldChanged += (_, _) => notifications++;
        var changes = new List<string?>();
        var cut = Render<MaviAutoComplete<string>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, model.Choice, v => { model.Choice = v; changes.Add(v); }, () => model.Choice)
            .Add(x => x.OnSearch, SearchFruits)
            .Add(x => x.OnReSet, () => _resets++)
            .Add(x => x.DebounceDelay, 0));

        await Type(cut, "");

        model.Choice.Should().BeNull();
        changes.Should().Equal([null]);
        notifications.Should().Be(1);
        editContext.GetValidationMessages().Should().ContainSingle();
        _resets.Should().Be(0, "deleting the text is not the clear button");
    }

    [Fact]
    public async Task LeavingWithUnmatchedText_RestoresTheValuesText()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await Type(cut, "zzz");

        await Input(cut).BlurAsync(new());

        _value.Should().Be("Apple");
        Input(cut).GetAttribute("value").Should().Be("Apple");
        cut.Instance.GetSelectedItem().Should().Be("Apple");
    }

    [Fact]
    public async Task LeavingWithoutAValue_KeepsTheTypedText()
    {
        var cut = RenderFruit();
        await Type(cut, "Kiwi");

        await Input(cut).BlurAsync(new());

        cut.Instance.GetCurrentText().Should().Be("Kiwi");
        Input(cut).GetAttribute("value").Should().Be("Kiwi");
    }

    // The value the parent sets while the user is typing replaces the typed text, and leaving keeps it.
    [Fact]
    public async Task LeavingAfterTheParentChangedTheValue_ShowsTheNewValue()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await Type(cut, "zzz");
        cut.Render(p => p.Add(x => x.Value, "Avocado"));

        await Input(cut).BlurAsync(new());

        Input(cut).GetAttribute("value").Should().Be("Avocado");
    }

    [Fact]
    public async Task ReturningBeforeTheBlurDelayEnds_KeepsTheTypedText()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await Type(cut, "zzz");

        var blurring = Input(cut).BlurAsync(new());
        await Input(cut).FocusAsync(new());
        await blurring;

        Input(cut).GetAttribute("value").Should().Be("zzz");
    }

    [Fact]
    public async Task ClickingAnOptionDuringTheBlurDelay_KeepsThePickedOption()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await Type(cut, "a");
        var option = cut.Find($"#{ID}-option-2");

        var blurring = Input(cut).BlurAsync(new());
        await option.ClickAsync(new());
        await blurring;

        _value.Should().Be("Avocado");
        Input(cut).GetAttribute("value").Should().Be("Avocado");
    }

    [Fact]
    public async Task LeavingAfterTypingOverASetSelection_RestoresItsDisplayText()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await cut.InvokeAsync(() => cut.Instance.SetSelection("Apple", "Apple (stored)"));
        await Type(cut, "zzz");

        await Input(cut).BlurAsync(new());

        Input(cut).GetAttribute("value").Should().Be("Apple (stored)");
    }

    [Fact]
    public async Task ClearOnSelect_TypingAndDeletingAfterAPick_KeepsTheValue_AndLeavingEmptiesTheText()
    {
        var cut = RenderFruit(p => p.Add(x => x.ClearOnSelect, true));
        await Type(cut, "a");
        await Input(cut).KeyDownAsync(Key.Enter);

        await Type(cut, "zzz");
        await Type(cut, "");
        _value.Should().Be("Apple", "the empty field never showed the value");

        await Type(cut, "zzz");
        await Input(cut).BlurAsync(new());

        _value.Should().Be("Apple");
        Input(cut).GetAttribute("value").Should().BeEmpty();
    }

    [Fact]
    public async Task EscapeOnBlankTextTypedOverAValue_EmptiesTheValueToo()
    {
        _value = "Apple";
        var cut = RenderFruit();
        await Type(cut, "  ");

        // The first Escape closes the list, the second clears.
        await Input(cut).KeyDownAsync(Key.Escape);
        await Input(cut).KeyDownAsync(Key.Escape);

        Input(cut).GetAttribute("value").Should().BeEmpty();
        _value.Should().BeNull();
    }

    private sealed class Basket
    {
        [Required]
        public string? Choice { get; set; }
    }

    private sealed class Fruit(string name)
    {
        public string Name => name;
    }

    private static Task<IEnumerable<string>> SearchFruits(string query) =>
        Task.FromResult<IEnumerable<string>>(Fruits.Where(f => f.StartsWith(query.Trim(), StringComparison.OrdinalIgnoreCase)).ToList());

    private Task<IEnumerable<string>> RecordedSearch(string query)
    {
        _searches.Add(query);
        return SearchFruits(query);
    }

    // Moves the clock past the debounce, then waits for the input event that started the search to finish.
    private async Task ElapseDebounce(Task typing)
    {
        _time.Advance(TimeSpan.FromMilliseconds(DEBOUNCE));
        await typing;
    }

    // Reset (a second Escape, the clear button or an app's cascade) drops the options. Blazor Server keeps the removed
    // options' handlers alive until the browser acknowledges the render, so a hover in that window still reaches the
    // component, and an exception there would end the circuit. bUnit drops removed handlers at once, so the test puts
    // the component in the state such a hover meets: the options dropped, an option's handler still live.
    [Fact]
    public async Task HoverAfterTheOptionsWereDropped_IsIgnored()
    {
        var cut = RenderFruit();
        await Type(cut, "a");
        var option = cut.FindAll("[role=option]")[1];

        typeof(MaviAutoComplete<string>)
            .GetField("_options", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(cut.Instance, null);
        var hover = () => option.TriggerEvent("onmouseenter", new MouseEventArgs());

        hover.Should().NotThrow();
        cut.FindAll("[role=option]").Should().BeEmpty();
        Input(cut).HasAttribute("aria-activedescendant").Should().BeFalse("no option is active");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Banana")]
    [InlineData("Apple")]
    public async Task ChoosingAnOption_NotifiesTheFieldOnce(string? bound)
    {
        var (cut, notifications) = RenderInForm(bound);
        await Type(cut, "Apple");

        await Input(cut).KeyDownAsync(Key.Enter);

        notifications().Should().Be(1);
    }

    [Theory]
    [InlineData("Apple")]
    [InlineData(null)]
    public async Task Reset_NotifiesTheFieldOnce(string? bound)
    {
        var (cut, notifications) = RenderInForm(bound);

        await cut.InvokeAsync(cut.Instance.Reset);

        notifications().Should().Be(1);
    }

    private (IRenderedComponent<MaviAutoComplete<string>> Cut, Func<int> Notifications) RenderInForm(string? bound)
    {
        var model = new Basket { Choice = bound };
        var editContext = new EditContext(model);
        var notifications = 0;
        editContext.OnFieldChanged += (_, _) => notifications++;
        var cut = Render<MaviAutoComplete<string>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Id, ID)
            .Bind(x => x.Value, model.Choice, v => model.Choice = v, () => model.Choice)
            .Add(x => x.OnSearch, SearchFruits)
            .Add(x => x.DebounceDelay, 0));

        return (cut, () => notifications);
    }

    // The script reads these at the moment Enter is pressed: it cancels Enter, so the form isn't submitted, while the
    // text in the field is neither the text that stands for the value nor the text a search found nothing for.
    [Fact]
    public async Task TypedText_LeavesTheValuesTextForTheScript()
    {
        _value = "Apple";
        var cut = RenderFruit();
        ValueText(cut).Should().Be("Apple");

        await Type(cut, "a");

        ValueText(cut).Should().Be("Apple");
        NoMatchText(cut).Should().BeNull();
    }

    [Theory]
    [InlineData(false, "Apple")]
    [InlineData(true, "")]
    public async Task ChosenOption_GivesTheTextTheFieldStandsAt(bool clearOnSelect, string expected)
    {
        var cut = RenderFruit(p => p.Add(x => x.ClearOnSelect, clearOnSelect));
        await Type(cut, "Apple");

        await Input(cut).KeyDownAsync(Key.Enter);

        ValueText(cut).Should().Be(expected);
    }

    [Fact]
    public async Task EmptiedField_StandsAtNoText()
    {
        _value = "Apple";
        var cut = RenderFruit();

        await Type(cut, "");

        _value.Should().BeNull();
        ValueText(cut).Should().BeEmpty();
    }

    [Fact]
    public void TextFromSetSelection_IsTheValuesText()
    {
        var cut = RenderFruit();

        cut.InvokeAsync(() => cut.Instance.SetSelection(null, "Stored"));

        ValueText(cut).Should().Be("Stored");
    }

    [Fact]
    public async Task SearchWithoutResults_MarksItsText_UntilASearchFindsSomething()
    {
        var cut = RenderFruit();

        await Type(cut, "zzz");
        NoMatchText(cut).Should().Be("zzz");

        await Type(cut, "a");
        NoMatchText(cut).Should().BeNull();
    }

    [Fact]
    public async Task FailedSearch_MarksNoText()
    {
        var cut = RenderAutoComplete(_ => throw new InvalidOperationException("the search failed"));

        await cut.Find("input").InputAsync(new() { Value = "zzz" });

        cut.Find("input").HasAttribute("data-mavi-no-match").Should().BeFalse();
    }

    // Enter can't search a shorter text, so without a value to lose the form may submit it.
    [Theory]
    [InlineData(null, "3")]
    [InlineData("Apple", null)]
    public void ShortestSearch_IsGivenOnlyWithoutAValue(string? bound, string? expected)
    {
        _value = bound;

        var cut = RenderFruit(p => p.Add(x => x.MinSearchLength, 3));

        Input(cut).GetAttribute("data-mavi-min-search").Should().Be(expected);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void DisabledOrReadonlyField_LeavesEnterAlone(bool disabled, bool readOnly)
    {
        _value = "Apple";

        var cut = RenderFruit(p => p.Add(x => x.Disabled, disabled).Add(x => x.Readonly, readOnly));

        ValueText(cut).Should().BeNull();
    }

    private static string? ValueText(IRenderedComponent<MaviAutoComplete<string>> cut) => Input(cut).GetAttribute("data-mavi-value-text");

    private static string? NoMatchText(IRenderedComponent<MaviAutoComplete<string>> cut) => Input(cut).GetAttribute("data-mavi-no-match");

    private IRenderedComponent<MaviAutoComplete<string>> RenderFruit(
        Action<ComponentParameterCollectionBuilder<MaviAutoComplete<string>>>? configure = null,
        int debounceDelay = 0) =>
        Render<MaviAutoComplete<string>>(p =>
        {
            p.Add(x => x.Id, ID)
                .Bind(x => x.Value, _value, v => _value = v)
                .Add(x => x.OnSearch, RecordedSearch)
                .Add(x => x.OnValueSelected, item => _selected.Add(item))
                .Add(x => x.OnReSet, () => _resets++)
                .Add(x => x.DebounceDelay, debounceDelay);
            configure?.Invoke(p);
        });

    private static Task Type(IRenderedComponent<MaviAutoComplete<string>> cut, string text) =>
        Input(cut).InputAsync(new() { Value = text });

    private static AngleSharp.Dom.IElement Input(IRenderedComponent<MaviAutoComplete<string>> cut) => cut.Find($"input#{ID}");

    // The attributes that name an element, as name=value.
    private static IEnumerable<string> Naming(AngleSharp.Dom.IElement element) =>
        element.Attributes.Where(a => a.Name is "aria-label" or "aria-labelledby").Select(a => $"{a.Name}={a.Value}");

    private Task<IEnumerable<string>> ControlledSearch(string query)
    {
        var search = new TaskCompletionSource<IEnumerable<string>>();
        _pendingSearches[query] = search;
        return search.Task;
    }

    private IRenderedComponent<MaviAutoComplete<string>> RenderAutoComplete(Func<string, Task<IEnumerable<string>>> search) =>
        Render<MaviAutoComplete<string>>(p => p
            .Bind(x => x.Value, _value, v => _value = v)
            .Add(x => x.OnSearch, search)
            .Add(x => x.DebounceDelay, 0));
}
