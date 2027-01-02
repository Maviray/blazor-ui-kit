using Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;
using Maviray.Blazor.Components.Material.Components.Interop;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Editors.Wysiwyg;

public class WysiwygEditorTests : ComponentTestBase
{
    private const string STORED_HTML = "<p>stored</p>";

    public WysiwygEditorTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Renders_Toolbar_And_EditableSurface()
    {
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-wysiwyg-toolbar]").Count.Should().Be(1);

        var surface = cut.Find("[data-mavi-wysiwyg-surface]");
        surface.GetAttribute("contenteditable").Should().Be("true");
        surface.GetAttribute("role").Should().Be("textbox");
    }

    [Fact]
    public async Task GetContentAsync_ReturnsHtml_FromModule()
    {
        JSInterop.SetupText("getHtml", "<p>hello</p>").SetVoidResult();

        var cut = Render<WysiwygEditor>();
        var html = await cut.Instance.GetContentAsync();

        html.Should().Be("<p>hello</p>");
    }

    // Blazor Server closes the connection on a message over 32 KB, so the script sends what it reads in parts.
    private static readonly string LARGE_HTML = $"<p>{new string('a', 100_000)}</p>";

    [Fact]
    public async Task GetContentAsync_ReturnsHtml_LargerThanOneMessage()
    {
        JSInterop.SetupText("getHtml", LARGE_HTML).SetVoidResult();
        var cut = Render<WysiwygEditor>();

        (await cut.Instance.GetContentAsync()).Should().Be(LARGE_HTML);
    }

    [Fact]
    public async Task GetTextAsync_ReturnsText_LargerThanOneMessage()
    {
        var text = new string('a', 100_000);
        JSInterop.SetupText("getText", text).SetVoidResult();
        var cut = Render<WysiwygEditor>();

        (await cut.Instance.GetTextAsync()).Should().Be(text);
    }

    [Fact]
    public async Task ToolbarCommand_RaisesContentChanged_WithHtml_LargerThanOneMessage()
    {
        JSInterop.SetupText("exec", LARGE_HTML).SetVoidResult();
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.Find("[data-mavi-cmd='bold']").ClickAsync(new());

        changes.Should().Equal(LARGE_HTML);
    }

    [Fact]
    public async Task Blur_RaisesContentChanged_WithHtml_LargerThanOneMessage()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await ReportContentAsync(cut, LARGE_HTML);

        changes.Should().Equal(LARGE_HTML);
    }

    // Nothing may look saved that isn't: the value stays as it was, and reading it fails.
    [Fact]
    public async Task ContentOverTheLimit_IsLogged_AndKeepsTheBoundValue()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddLogging(logging => logging.AddProvider(logs));
        var tooLarge = new string('a', TextReceiver.MAX_BYTES + 1);
        JSInterop.SetupText("getHtml", tooLarge).SetVoidResult();
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await ReportContentAsync(cut, tooLarge);
        var read = () => cut.Instance.GetContentAsync();

        changes.Should().BeEmpty();
        logs.Entries.Should().ContainSingle(entry => entry.Level == LogLevel.Error);
        await read.Should().ThrowAsync<InvalidOperationException>();
    }

    // The browser's script reports the content when focus leaves; the first receiver it is given takes it.
    private Task ReportContentAsync(IRenderedComponent<WysiwygEditor> cut, string html) =>
        cut.InvokeAsync(() => ScriptText.SendAsync(JSInterop.Invocations["initialize"].Last().Arguments[2], html));

    [Fact]
    public async Task SetContentAsync_CallsModule_And_RaisesContentChanged()
    {
        JSInterop.SetupVoid("setHtml", _ => true).SetVoidResult();
        string? changed = null;

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, v => changed = v)));

        await cut.Instance.SetContentAsync("<p>abc</p>");

        changed.Should().Be("<p>abc</p>");
        JSInterop.VerifyInvoke("setHtml");
    }

    [Fact]
    public async Task Save_Invokes_OnSave_WithCurrentHtml()
    {
        JSInterop.SetupText("getHtml", "<p>saved</p>").SetVoidResult();
        string? saved = null;

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, v => saved = v)));

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().Be("<p>saved</p>");
    }

    [Fact]
    public async Task Refresh_WithProvider_LoadsReturnedHtml()
    {
        JSInterop.SetupVoid("setHtml", _ => true).SetVoidResult();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ShowRefreshButton, true)
            .Add(x => x.RefreshContentProvider, () => Task.FromResult<string?>("<p>fresh</p>")));

        await cut.Find("[data-mavi-wysiwyg-refresh]").ClickAsync(new());

        JSInterop.VerifyInvoke("setHtml");
        var invocation = JSInterop.Invocations["setHtml"].Last();
        invocation.Arguments[1].Should().Be("<p>fresh</p>");
    }

    [Fact]
    public async Task Refresh_WithNullProvider_ClearsSurface()
    {
        JSInterop.SetupVoid("setHtml", _ => true).SetVoidResult();

        var cut = Render<WysiwygEditor>(p => p.Add(x => x.ShowRefreshButton, true));

        await cut.Find("[data-mavi-wysiwyg-refresh]").ClickAsync(new());

        var invocation = JSInterop.Invocations["setHtml"].Last();
        invocation.Arguments[1].Should().Be(string.Empty);
    }

    [Fact]
    public async Task BoldButton_Invokes_Exec_Bold()
    {
        JSInterop.SetupText("exec", "<b>x</b>").SetVoidResult();

        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-cmd='bold']").ClickAsync(new());

        var invocation = JSInterop.Invocations["exec"].Last();
        invocation.Arguments[1].Should().Be("bold");
    }

    [Fact]
    public void InlineGroup_Renders_AllFiveButtons()
    {
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-cmd='bold']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='italic']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='underline']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='strikeThrough']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='removeFormat']").Count.Should().Be(1);
    }

    [Fact]
    public async Task StylePopover_Toggles_Open_And_Closed()
    {
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-popover='style']").Count.Should().Be(0);

        await cut.Find("[data-mavi-popover-toggle='style']").ClickAsync(new());
        cut.FindAll("[data-mavi-popover='style']").Count.Should().Be(1);

        await cut.Find("[data-mavi-popover-toggle='style']").ClickAsync(new());
        cut.FindAll("[data-mavi-popover='style']").Count.Should().Be(0);
    }

    [Theory]
    [InlineData("insertUnorderedList")]
    [InlineData("insertOrderedList")]
    public async Task ListButtons_Invoke_Exec(string command)
    {
        JSInterop.SetupText("exec", "<ul></ul>").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find($"[data-mavi-cmd='{command}']").ClickAsync(new());

        JSInterop.Invocations["exec"].Last().Arguments[1].Should().Be(command);
    }

    [Fact]
    public async Task AlignCenter_Invokes_Exec_justifyCenter()
    {
        JSInterop.SetupText("exec", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='paragraph']").ClickAsync(new());
        await cut.Find("[data-mavi-cmd='justifyCenter']").ClickAsync(new());

        JSInterop.Invocations["exec"].Last().Arguments[1].Should().Be("justifyCenter");
    }

    [Fact]
    public async Task FontFamily_Selection_Invokes_setFontName()
    {
        JSInterop.SetupText("setFontName", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='font']").ClickAsync(new());
        await cut.Find("[data-mavi-font='Georgia']").ClickAsync(new());

        JSInterop.Invocations["setFontName"].Last().Arguments[1].Should().Be("Georgia");
    }

    [Fact]
    public async Task ForeColor_Selection_Invokes_setForeColor()
    {
        JSInterop.SetupText("setForeColor", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='color']").ClickAsync(new());
        await cut.Find("[data-mavi-forecolor='#e03131']").ClickAsync(new());

        JSInterop.Invocations["setForeColor"].Last().Arguments[1].Should().Be("#e03131");
    }

    [Fact]
    public async Task LinkDialog_Insert_Invokes_insertLink()
    {
        JSInterop.SetupText("insertLink", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        await cut.Find("[data-mavi-link-url]").InputAsync("https://example.com");
        await cut.Find("[data-mavi-link-text]").InputAsync("Example");
        await cut.Find("[data-mavi-link-insert]").ClickAsync(new());

        var inv = JSInterop.Invocations["insertLink"].Last();
        inv.Arguments[1].Should().Be("https://example.com");
        inv.Arguments[2].Should().Be("Example");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JavaScript:alert(1)")]
    [InlineData(" javascript:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    public async Task LinkDialog_RefusesScriptUrls(string url)
    {
        JSInterop.SetupText("insertLink", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        await cut.Find("[data-mavi-link-url]").InputAsync(url);
        await cut.Find("[data-mavi-link-insert]").ClickAsync(new());

        JSInterop.Invocations.Identifiers.Should().NotContain("insertLink");
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("mailto:someone@example.com")]
    [InlineData("/docs/page")]
    [InlineData("#section")]
    public async Task LinkDialog_InsertsSafeUrls(string url)
    {
        JSInterop.SetupText("insertLink", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        await cut.Find("[data-mavi-link-url]").InputAsync(url);
        await cut.Find("[data-mavi-link-insert]").ClickAsync(new());

        JSInterop.Invocations["insertLink"].Last().Arguments[1].Should().Be(url);
    }

    [Fact]
    public async Task PickingImage_Embeds_Base64_Via_insertImage()
    {
        JSInterop.SetupText("insertImage", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        var file = InputFileContent.CreateFromText("PNGDATA", "pic.png", contentType: "image/png");
        cut.FindComponent<InputFile>().UploadFiles(file);

        await cut.WaitForAssertionAsync(() => JSInterop.Invocations.Identifiers.Should().Contain("insertImage"));

        JSInterop.Invocations["insertImage"].Last().Arguments[1]!.ToString()
            .Should().Be("data:image/png;base64,UE5HREFUQQ==");
    }

    [Fact]
    public async Task TableGrid_Insert_Invokes_insertTable_WithDimensions()
    {
        JSInterop.SetupText("insertTable", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='table']").ClickAsync(new());
        await cut.Find("[data-mavi-table-cell='3x4']").ClickAsync(new());

        var inv = JSInterop.Invocations["insertTable"].Last();
        inv.Arguments[1].Should().Be(3); // rows
        inv.Arguments[2].Should().Be(4); // cols
    }

    [Fact]
    public async Task CodeView_Toggle_Shows_RawHtml_Textarea()
    {
        JSInterop.SetupText("getHtml", "<p>raw</p>").SetVoidResult();
        JSInterop.SetupVoid("setHtml", _ => true).SetVoidResult();
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Count.Should().Be(0);

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        var textarea = cut.Find("[data-mavi-wysiwyg-codearea]");
        textarea.GetAttribute("value").Should().Contain("<p>raw</p>");

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        JSInterop.VerifyInvoke("setHtml");
    }

    [Fact]
    public async Task Fullscreen_Toggle_Adds_FixedInset_Class()
    {
        JSInterop.SetupVoid("toggleFullscreen", _ => true).SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-wysiwyg-fullscreen]").ClickAsync(new());

        cut.Find("[data-mavi-wysiwyg-root]").GetAttribute("class").Should().Contain("fixed");
    }

    // Without the button that leaves fullscreen, the editor would cover the page for good.
    [Theory]
    [InlineData(nameof(WysiwygEditor.ReadOnly), true)]
    [InlineData(nameof(WysiwygEditor.ShowFullscreenButton), false)]
    public async Task Fullscreen_IsLeft_WhenItsButtonGoes(string parameter, bool value)
    {
        var cut = Render<WysiwygEditor>();
        await cut.Find("[data-mavi-wysiwyg-fullscreen]").ClickAsync(new());

        cut.Render(p => p.TryAdd(parameter, value));

        IsFullscreen(cut).Should().BeFalse();
        JSInterop.Invocations["toggleFullscreen"].Select(i => i.Arguments[1]).Should().Equal(true, false);

        cut.Render(p => p.TryAdd(parameter, !value));

        IsFullscreen(cut).Should().BeFalse();
    }

    // An app may disable the editor only while it saves, so that alone doesn't end fullscreen. The way out stays.
    [Fact]
    public async Task Fullscreen_CanBeLeft_WhileDisabled()
    {
        var cut = Render<WysiwygEditor>();
        await cut.Find("[data-mavi-wysiwyg-fullscreen]").ClickAsync(new());

        cut.Render(p => p.Add(x => x.Disabled, true));

        IsFullscreen(cut).Should().BeTrue();
        var button = cut.Find("[data-mavi-wysiwyg-fullscreen]");
        IsDisabled(button).Should().BeFalse();
        button.ClassList.Should().Contain("pointer-events-auto", "a disabled editor ignores the pointer");
        IsDisabled(cut.Find("[data-mavi-cmd='bold']")).Should().BeTrue();

        await button.ClickAsync(new());

        IsFullscreen(cut).Should().BeFalse();
        JSInterop.Invocations["toggleFullscreen"].Select(i => i.Arguments[1]).Should().Equal(true, false);
        IsDisabled(cut.Find("[data-mavi-wysiwyg-fullscreen]")).Should().BeTrue();

        await cut.Find("[data-mavi-wysiwyg-fullscreen]").ClickAsync(new());

        IsFullscreen(cut).Should().BeFalse("a disabled editor doesn't go to fullscreen");
    }

    private static bool IsFullscreen(IRenderedComponent<WysiwygEditor> cut) =>
        cut.Find("[data-mavi-wysiwyg-root]").ClassList.Contains("fixed");

    [Fact]
    public void ReadOnly_Hides_Toolbar_And_Locks_Surface()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.ReadOnly, true));

        cut.Find("[data-mavi-wysiwyg-toolbar]").HasAttribute("hidden").Should().BeTrue();
        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("contenteditable").Should().Be("false");
    }

    [Fact]
    public async Task Disabled_Prevents_Exec()
    {
        JSInterop.SetupText("exec", "").SetVoidResult();
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Disabled, true));

        // When Disabled the toolbar still renders (only ReadOnly hides it), but every
        // command handler guards on IsInteractive, so clicking Bold must not call exec.
        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("contenteditable").Should().Be("false");
        await cut.Find("[data-mavi-cmd='bold']").ClickAsync(new());
        JSInterop.Invocations.Identifiers.Should().NotContain("exec");
    }

    [Fact]
    public async Task Disabled_Prevents_Save()
    {
        JSInterop.SetupText("getHtml", "<p>x</p>").SetVoidResult();
        var saved = false;

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Disabled, true)
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, _ => saved = true)));

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().BeFalse();
    }

    [Fact]
    public void FontSize_Toggle_ShowsDefaultSize()
    {
        var cut = Render<WysiwygEditor>();

        cut.Find("[data-mavi-popover-toggle='fontsize']").TextContent.Should().Contain("16px");
    }

    [Fact]
    public async Task FontSize_Selection_Invokes_setFontSize()
    {
        JSInterop.SetupText("setFontSize", "").SetVoidResult();
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='fontsize']").ClickAsync(new());
        await cut.Find("[data-mavi-fontsize='24']").ClickAsync(new());

        JSInterop.Invocations["setFontSize"].Last().Arguments[1].Should().Be("24px");
    }

    [Fact]
    public void Surface_HasDefaultAccessibleName_WhenNoTitle()
    {
        var cut = Render<WysiwygEditor>();

        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("aria-label").Should().Be("Rich text editor");
    }

    [Fact]
    public void Surface_UsesTitle_AsAccessibleName_WhenProvided()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Title, "Bio editor"));

        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("aria-label").Should().Be("Bio editor");
    }

    // Start-up: the surface renders empty and receives Content only after "initialize" and "setHtml".
    // A planned JS call without a result stays pending, which holds the editor in that window.

    [Fact]
    public async Task GetContentAsync_WhileEditorStarts_ReturnsContent()
    {
        JSInterop.SetupVoid("initialize", _ => true);
        JSInterop.SetupText("getHtml", string.Empty).SetVoidResult();

        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);
    }

    [Fact]
    public async Task Save_WhileEditorStarts_SavesContent_AndKeepsTheBoundValue()
    {
        JSInterop.SetupVoid("initialize", _ => true);
        JSInterop.SetupText("getHtml", string.Empty).SetVoidResult();
        string? saved = null;
        var changes = new List<string?>();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add))
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, v => saved = v)));

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().Be(STORED_HTML);
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task CodeView_WhileEditorStarts_ShowsContent_AndSwitchingBackKeepsIt()
    {
        JSInterop.SetupVoid("initialize", _ => true);
        JSInterop.SetupText("getHtml", string.Empty).SetVoidResult();
        var changes = new List<string?>();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        cut.Find("[data-mavi-wysiwyg-codearea]").GetAttribute("value").Should().Be(STORED_HTML);

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        changes.Should().BeEmpty();
        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);
    }

    [Fact]
    public async Task GetContentAsync_ReadsTheSurface_OnceStartupHasWrittenContent()
    {
        var writeStored = JSInterop.SetupVoid("setHtml", _ => true);
        JSInterop.SetupText("getHtml", "<p>typed</p>").SetVoidResult();

        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);

        writeStored.SetVoidResult();
        string? html = null;
        await cut.InvokeAsync(async () => html = await cut.Instance.GetContentAsync());

        html.Should().Be("<p>typed</p>");
    }

    [Fact]
    public async Task Blur_WhileStartupWritesContent_KeepsTheBoundValue()
    {
        JSInterop.SetupVoid("setHtml", _ => true);
        var changes = new List<string?>();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        // The browser reports the still-empty surface when it loses focus.
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync(string.Empty));

        changes.Should().BeEmpty();
        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);
    }

    [Fact]
    public async Task SetContentAsync_WhileStartupWritesContent_LeavesTheNewContentOnTheSurface()
    {
        var writeStored = JSInterop.SetupVoid("setHtml", call => Equals(call.Arguments[1], STORED_HTML));
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        await cut.InvokeAsync(() => cut.Instance.SetContentAsync("<p>new</p>"));
        writeStored.SetVoidResult();
        await cut.InvokeAsync(() => { });

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>new</p>");
    }

    [Fact]
    public async Task Dispose_WhileEditorStarts_DisposesTheModule_AndStopsStartup()
    {
        var initialize = JSInterop.SetupVoid("initialize", _ => true);
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        await DisposeComponentsAsync();
        initialize.SetVoidResult();
        await cut.InvokeAsync(() => { });

        JSInterop.Invocations.Identifiers.Should().Contain("dispose").And.NotContain("setHtml");
    }

    // The editor's frame is the text box's border too. As a block, it leaves no strip of the editor below it.
    [Fact]
    public async Task CodeView_Textarea_FillsTheEditorsFrame_WithoutABorderOfItsOwn()
    {
        JSInterop.SetupText("getHtml", "<p>raw</p>").SetVoidResult();
        JSInterop.SetupVoid("setHtml", _ => true);
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        var textarea = cut.Find("[data-mavi-wysiwyg-codearea]");
        ShouldHaveClasses(textarea, "block", "border-0", "focus:ring-0", "rounded-b-[inherit]");
        textarea.ClassList.Should().NotContain(["border", "outline-none"]);
    }

    // A child's background is painted over its parent's border, so a square one cuts the frame's rounded corners. The
    // corners are inherited: they stay square in fullscreen, and follow a Class of the app.
    [Fact]
    public void ToolbarAndSurface_TakeTheFramesRoundedCorners()
    {
        var cut = Render<WysiwygEditor>();

        cut.Find("[data-mavi-wysiwyg-root]").ClassList.Should().Contain("rounded-md");
        ShouldHaveClasses(cut.Find("[data-mavi-wysiwyg-toolbar]"), "rounded-t-[inherit]");
        ShouldHaveClasses(cut.Find("[data-mavi-wysiwyg-surface]"), "rounded-b-[inherit]");
    }

    [Fact]
    public void ReadOnlySurface_TakesAllFourCorners_BecauseTheToolbarIsHidden()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.ReadOnly, true));

        ShouldHaveClasses(cut.Find("[data-mavi-wysiwyg-surface]"), "rounded-[inherit]");
    }

    private static void ShouldHaveClasses(AngleSharp.Dom.IElement element, params string[] classNames)
    {
        element.ClassList.Should().Contain(classNames);
        foreach (var className in classNames)
            LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector(className));
    }

    [Fact]
    public async Task Editor_UsesRoleTokensOnly()
    {
        var cut = Render<WysiwygEditor>();

        foreach (var popover in new[] { "style", "paragraph", "font", "fontsize", "color", "link", "table" })
        {
            var toggle = cut.FindAll($"[data-mavi-popover-toggle='{popover}']");
            if (toggle.Count == 0) continue;
            await toggle[0].ClickAsync(new());
            RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
        }

        await cut.Find("[data-mavi-table-cell='2x2']").MouseOverAsync();
        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
    }

    // The editor never writes its Content parameter: a parent re-render re-sends it and would reset the write.
    // It keeps the HTML it holds privately, and a Content the parent changes replaces that HTML.

    private static int SetHtmlCalls(BunitJSInterop js, string html) =>
        js.Invocations["setHtml"].Count(i => Equals(i.Arguments[1], html));

    [Fact]
    public async Task Edit_DoesNotWriteContentParameter()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, "<p>a</p>")
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));

        changes.Should().Equal("<p>b</p>");
        cut.Instance.Content.Should().Be("<p>a</p>");
    }

    [Fact]
    public async Task SameEditTwice_RaisesContentChangedOnce()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, "<p>a</p>")
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));

        changes.Should().Equal("<p>b</p>");
    }

    [Fact]
    public void ParentChangesContent_WritesItToTheSurface()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, "<p>a</p>")
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        cut.Render(p => p.Add(x => x.Content, "<p>c</p>"));

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>c</p>");
        changes.Should().BeEmpty();
    }

    // Links in the content take the primary text token, which keeps 4.5:1 on white; the numbered shades don't all do.
    [Fact]
    public void Stylesheet_ColorsLinksWithThePrimaryTextToken()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src",
            "Maviray.Blazor.Components.Material", "Components", "Editors", "Wysiwyg", "WysiwygEditor.razor.css"));

        css.Should().Contain("color: var(--theme-primary-text)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(css);
    }

    [Fact]
    public void ParentChangesContent_WritesItSanitized()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>x</p><script>alert(1)</script>"));

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>x</p>");
    }

    [Theory]
    [InlineData(nameof(JSDisconnectedException))]
    [InlineData(nameof(ObjectDisposedException))]
    public void ParentChangesContent_WhenTheCircuitIsGone_LogsNothing(string failure)
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        Exception gone = failure == nameof(JSDisconnectedException)
            ? new JSDisconnectedException("gone")
            : new ObjectDisposedException("module");
        JSInterop.SetupVoid("setHtml", call => Equals(call.Arguments[1], "<p>c</p>")).SetException(gone);
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>c</p>"));

        logs.Entries.Should().NotContain(entry => entry.Level >= LogLevel.Warning);
    }

    [Fact]
    public void ParentChangesContent_WhenTheScriptFails_LogsTheError()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        JSInterop.SetupVoid("setHtml", call => Equals(call.Arguments[1], "<p>c</p>")).SetException(new JSException("broken"));
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>c</p>"));

        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Error && entry.Message.Contains("broken"));
    }

    [Fact]
    public async Task BoundEcho_WritesNothing()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));
        var before = JSInterop.Invocations["setHtml"].Count;

        cut.Render(p => p.Add(x => x.Content, "<p>b</p>"));

        JSInterop.Invocations["setHtml"].Count.Should().Be(before);
    }

    [Fact]
    public async Task UnboundRerender_KeepsTheEdit()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));
        var startup = SetHtmlCalls(JSInterop, "<p>a</p>");
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>a</p>"));

        SetHtmlCalls(JSInterop, "<p>a</p>").Should().Be(startup);
    }

    // bUnit does no layout, so these check that the script which keeps a popover in the window is asked to, once for
    // each popover that opens.
    [Theory]
    [InlineData("style")]
    [InlineData("paragraph")]
    [InlineData("font")]
    [InlineData("fontsize")]
    [InlineData("color")]
    [InlineData("link")]
    [InlineData("table")]
    public async Task OpenedPopover_IsKeptInsideTheWindow(string popover)
    {
        var cut = Render<WysiwygEditor>();

        await cut.Find($"[data-mavi-popover-toggle='{popover}']").ClickAsync(new());
        cut.Render();

        JSInterop.Invocations["keepPopoverInWindow"].Should().ContainSingle();
    }

    // A disabled control is skipped by Tab, can't be activated and is announced as unavailable.
    private const string TOOLBAR_CONTROLS = "[data-mavi-wysiwyg-toolbar] button, [data-mavi-wysiwyg-toolbar] input";

    private static bool IsDisabled(AngleSharp.Dom.IElement element) =>
        element.HasAttribute("disabled") || element.Closest("fieldset[disabled]") is not null;

    [Fact]
    public async Task Disabled_DisablesEveryToolbarControl_UntilItIsSwitchedOff()
    {
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.ShowRefreshButton, true));
        await cut.Find("[data-mavi-popover-toggle='table']").ClickAsync(new());

        cut.Render(p => p.Add(x => x.Disabled, true));

        cut.FindAll(TOOLBAR_CONTROLS).Should().NotBeEmpty().And.OnlyContain(e => IsDisabled(e));

        cut.Render(p => p.Add(x => x.Disabled, false));

        cut.FindAll(TOOLBAR_CONTROLS).Should().NotBeEmpty().And.OnlyContain(e => !IsDisabled(e));
    }

    [Theory]
    [InlineData(nameof(WysiwygEditor.Disabled))]
    [InlineData(nameof(WysiwygEditor.ReadOnly))]
    public async Task SwitchingTheEditorOff_ClosesTheOpenPopover_ForGood(string parameter)
    {
        var cut = Render<WysiwygEditor>();
        await cut.Find("[data-mavi-popover-toggle='table']").ClickAsync(new());

        cut.Render(p => p.TryAdd(parameter, true));

        cut.FindAll("[data-mavi-popover]").Should().BeEmpty();

        cut.Render(p => p.TryAdd(parameter, false));

        cut.FindAll("[data-mavi-popover]").Should().BeEmpty();
    }

    // The browser's script reports what is typed into the source; the second receiver it is given takes it.
    private Task TypeSourceAsync(IRenderedComponent<WysiwygEditor> cut, string html) =>
        cut.InvokeAsync(() => ScriptText.SendAsync(JSInterop.Invocations["initialize"].Last().Arguments[3], html));

    // Opens the code view on stored content and types other HTML into it, without leaving it.
    private async Task<IRenderedComponent<WysiwygEditor>> RenderWithEditedCodeView(List<string?> changes)
    {
        JSInterop.SetupText("getHtml", STORED_HTML).SetVoidResult();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        await TypeSourceAsync(cut, "<p>edited</p>");

        return cut;
    }

    [Fact]
    public async Task CodeView_ReadOnly_AppliesTheTypedSource_Sanitized_Once()
    {
        var changes = new List<string?>();
        var cut = await RenderWithEditedCodeView(changes);
        await TypeSourceAsync(cut, "<p>typed</p><script>alert(1)</script>");

        cut.Render(p => p.Add(x => x.ReadOnly, true));

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Should().BeEmpty();
        cut.Find("[data-mavi-wysiwyg-surface]").ClassList.Should().NotContain("hidden");
        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>typed</p>");

        cut.Render(p => p.Add(x => x.ReadOnly, false));
        cut.Render(p => p.Add(x => x.ReadOnly, true));

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Should().BeEmpty();
        changes.Should().Equal("<p>typed</p>");
    }

    // The source shows what the page holds, which the browser may have written differently from the Content.
    [Fact]
    public async Task CodeView_ReadOnly_WithUnchangedSource_RaisesNothing()
    {
        JSInterop.SetupText("getHtml", "<p>rewritten by the browser</p>").SetVoidResult();
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));
        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        cut.Render(p => p.Add(x => x.ReadOnly, true));

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Should().BeEmpty();
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task CodeView_ReadOnly_WithNewContent_ShowsTheNewContent()
    {
        var changes = new List<string?>();
        var cut = await RenderWithEditedCodeView(changes);

        cut.Render(p => p.Add(x => x.ReadOnly, true).Add(x => x.Content, "<p>from the app</p>"));

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Should().BeEmpty();
        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>from the app</p>");
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task CodeView_ReadOnly_WhenTheParentRendersAgainOnTheChange_RaisesOnce()
    {
        JSInterop.SetupText("getHtml", STORED_HTML).SetVoidResult();
        var changes = new List<string?>();
        IRenderedComponent<WysiwygEditor>? cut = null;
        cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, value =>
            {
                changes.Add(value);
                // ReSharper disable once AccessToModifiedClosure - the handler runs after the render that assigns cut
                cut!.Render(again => again.Add(x => x.Content, value).Add(x => x.ReadOnly, true));
            })));
        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        await TypeSourceAsync(cut, "<p>edited</p>");

        cut.Render(p => p.Add(x => x.ReadOnly, true));

        changes.Should().Equal("<p>edited</p>");
        JSInterop.Invocations["setHtml"].Count(i => Equals(i.Arguments[1], "<p>edited</p>")).Should().Be(1);
    }

    [Fact]
    public async Task CodeView_Disabled_DisablesTheTextarea_UntilItIsSwitchedOff()
    {
        var cut = await RenderWithEditedCodeView([]);

        cut.Render(p => p.Add(x => x.Disabled, true));

        cut.Find("[data-mavi-wysiwyg-codearea]").HasAttribute("disabled").Should().BeTrue();

        cut.Render(p => p.Add(x => x.Disabled, false));

        var textarea = cut.Find("[data-mavi-wysiwyg-codearea]");
        textarea.HasAttribute("disabled").Should().BeFalse();
        (await cut.Instance.GetContentAsync()).Should().Be("<p>edited</p>");
    }

    [Fact]
    public async Task CodeView_ReadOnlySwitchedOnWhileItOpens_StaysClosed()
    {
        var read = JSInterop.SetupText("getHtml", STORED_HTML);
        var cut = Render<WysiwygEditor>();
        var opening = cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        cut.Render(p => p.Add(x => x.ReadOnly, true));
        read.SetVoidResult();
        await opening;

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Should().BeEmpty();
    }

    // While the code view is open, the HTML source in it is the editor's content.

    private string? CodeAreaValue(IRenderedComponent<WysiwygEditor> cut) =>
        cut.Find("[data-mavi-wysiwyg-codearea]").GetAttribute("value");

    [Fact]
    public async Task CodeView_Save_SavesTheEditedHtml_Sanitized()
    {
        JSInterop.SetupText("getHtml", STORED_HTML).SetVoidResult();
        string? saved = null;
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add))
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, v => saved = v)));
        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        await TypeSourceAsync(cut, "<p>edited</p><script>alert(1)</script>");

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().Be("<p>edited</p>");
        changes.Should().Equal("<p>edited</p>");
        CodeAreaValue(cut).Should().Be("<p>edited</p>");
        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>edited</p>");
    }

    // The commands work on the surface, which the code view hides, so they would do nothing.
    [Fact]
    public async Task CodeView_DisablesTheFormattingControls_UntilItIsLeft()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.ShowSaveButton, true).Add(x => x.ShowRefreshButton, true));
        string[] stay = ["Refresh", "Save", "Code view", "Fullscreen"];
        var all = cut.FindAll(TOOLBAR_CONTROLS).Count;

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        cut.FindAll(TOOLBAR_CONTROLS).Where(control => !IsDisabled(control)).Select(control => control.GetAttribute("title"))
            .Should().Equal(stay);
        string[] dimmed = ["*:opacity-40", "*:pointer-events-none"];
        cut.Find("[data-mavi-cmd='bold']").Closest("fieldset")!.ClassList.Should().Contain(dimmed);
        foreach (var className in dimmed)
            LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector(className));

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        cut.FindAll(TOOLBAR_CONTROLS).Where(control => !IsDisabled(control)).Should().HaveCount(all).And.HaveCountGreaterThan(stay.Length);
    }

    [Fact]
    public async Task CodeView_ClosesAnOpenPopover_AndRunsNoCommand()
    {
        var cut = Render<WysiwygEditor>();
        await cut.Find("[data-mavi-popover-toggle='table']").ClickAsync(new());

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        cut.FindAll("[data-mavi-popover]").Should().BeEmpty();

        // A click made before the page has heard that the button is disabled.
        await cut.Find("[data-mavi-cmd='bold']").ClickAsync(new());
        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());

        JSInterop.Invocations.Identifiers.Should().NotContain("exec");
        cut.FindAll("[data-mavi-popover]").Should().BeEmpty();
    }

    // The script reports a long source only when the user pauses, so reading it asks for what is still missing.
    [Fact]
    public async Task CodeView_GetContentAsync_IncludesTypingNotReportedYet()
    {
        var cut = await RenderWithEditedCodeView([]);
        JSInterop.SetupVoid("reportSource", _ =>
        {
            TypeSourceAsync(cut, "<p>edited further</p>").GetAwaiter().GetResult();
            return true;
        }).SetVoidResult();

        (await cut.Instance.GetContentAsync()).Should().Be("<p>edited further</p>");
    }

    [Fact]
    public async Task CodeView_GetContentAsync_ReturnsTheEditedHtml_Sanitized()
    {
        var changes = new List<string?>();
        var cut = await RenderWithEditedCodeView(changes);
        await TypeSourceAsync(cut, "<p onclick=\"alert(1)\">typed</p>");
        string? html = null;

        await cut.InvokeAsync(async () => html = await cut.Instance.GetContentAsync());

        html.Should().Be("<p>typed</p>");
        changes.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CodeView_ContentSetFromCode_ShowsInTheSource_AndSurvivesLeavingIt(bool throughParameter)
    {
        var changes = new List<string?>();
        var cut = await RenderWithEditedCodeView(changes);

        if (throughParameter)
        {
            cut.Render(p => p.Add(x => x.Content, "<p>from code</p>"));
        }
        else
        {
            await cut.InvokeAsync(() => cut.Instance.SetContentAsync("<p>from code</p>"));
        }

        CodeAreaValue(cut).Should().Be("<p>from code</p>");

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>from code</p>");
        changes.Should().NotContain("<p>edited</p>");
    }

    // What code put in the source is already applied, so switching ReadOnly on afterwards raises nothing more.
    [Fact]
    public async Task CodeView_ReadOnly_AfterContentSetFromCode_RaisesNothingMore()
    {
        var changes = new List<string?>();
        var cut = await RenderWithEditedCodeView(changes);
        await cut.InvokeAsync(() => cut.Instance.SetContentAsync("<p>from code</p>"));

        var writes = JSInterop.Invocations["setHtml"].Count;

        cut.Render(p => p.Add(x => x.ReadOnly, true));

        changes.Should().Equal("<p>from code</p>");
        JSInterop.Invocations["setHtml"].Should().HaveCount(writes);
    }

    [Fact]
    public async Task CodeView_ReadOnly_AfterTheAppChangesContent_RaisesNothing()
    {
        var changes = new List<string?>();
        var cut = await RenderWithEditedCodeView(changes);
        cut.Render(p => p.Add(x => x.Content, "<p>from the app</p>"));

        var writes = JSInterop.Invocations["setHtml"].Count;

        cut.Render(p => p.Add(x => x.ReadOnly, true));

        changes.Should().BeEmpty();
        JSInterop.Invocations["setHtml"].Should().HaveCount(writes);
    }
}
