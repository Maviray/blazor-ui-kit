using Maviray.Blazor.Components.Core.Constants;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Core.Extensions;
using Ganss.Xss;
using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;

public partial class WysiwygEditor : IAsyncDisposable
{
    private const string JS_MODULE_PATH =
        "./_content/Maviray.Blazor.Components.Material/js/maviWysiwygJsInterop.js";

    private ElementReference _surfaceRef;

    // Set only once start-up has written the HTML to the surface, so every "_jsModule is null" check also covers
    // start-up: reads return the HTML and commands do nothing. _importedModule is kept for disposal.
    private IJSObjectReference? _jsModule;
    private IJSObjectReference? _importedModule;
    private bool _disposed;
    private DotNetObjectReference<WysiwygEditor>? _dotNetRef;

    // What the script reports without being asked: the content when focus leaves it, and the source as it is typed.
    private DotNetObjectReference<TextReceiver>? _contentReceiver;
    private DotNetObjectReference<TextReceiver>? _sourceReceiver;
    private readonly OutsideClickListener _outsideClick = new();
    private IHtmlSanitizer _sanitizer = WysiwygHtmlSanitizer.Default;
    private static readonly ThemeRoleClassSet _primary = ThemeRoleClasses.For(ThemeColorScheme.Primary);
    private string? _openPopover;

    // The popover last moved into the window, so each one is moved once, after the render that opens it.
    private string? _placedPopover;
    private string _linkUrl = string.Empty;
    private string _linkText = string.Empty;

    // The editor's current sanitized HTML, and the last Content parameter seen. The editor never writes Content: a
    // parent re-render re-sends it and would reset the write. A Content the parent changes replaces _html.
    private string? _html;
    private string? _lastContent;

    // The most pasted or dropped HTML that is read, well above a long document with a few embedded pictures.
    private const long MAX_INSERTED_HTML_BYTES = 10 * 1024 * 1024;

    private const int TABLE_GRID_MAX = 8;
    private int _tableHoverRows;
    private int _tableHoverCols;

    [Inject] private IJSRuntime? JsRuntime { get; set; }

    [Inject] private IServiceProvider ServiceProvider { get; set; } = default!;

    #region Content parameters

    [Parameter] public string? Content { get; set; }
    [Parameter] public EventCallback<string?> ContentChanged { get; set; }
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public string MinHeight { get; set; } = "240px";

    #endregion

    #region Save / Refresh parameters

    [Parameter] public bool ShowSaveButton { get; set; }
    [Parameter] public EventCallback<string> OnSave { get; set; }
    [Parameter] public bool ShowRefreshButton { get; set; }
    [Parameter] public Func<Task<string?>>? RefreshContentProvider { get; set; }

    #endregion

    #region Code view / fullscreen parameters

    [Parameter] public bool ShowCodeViewButton { get; set; } = true;
    [Parameter] public bool ShowFullscreenButton { get; set; } = true;

    private bool _codeView;
    private bool _fullscreen;

    // Whether the script keeps the page behind the editor from scrolling. It follows _fullscreen after each render.
    private bool _pageLocked;
    private string _codeHtml = string.Empty;

    // The source as the surface holds it, to tell whether the user has typed anything that is not applied yet. Only
    // this one is rendered: what is typed is on the page already, and may be ahead of what .NET has heard of.
    private string _appliedCodeHtml = string.Empty;
    private int _codeAreaKey;

    #endregion

    #region Font / color parameters

    [Parameter] public IEnumerable<string>? FontFamilies { get; set; }
    [Parameter] public IEnumerable<string>? ColorPalette { get; set; }
    [Parameter] public IEnumerable<int>? FontSizes { get; set; }

    private IEnumerable<string> EffectiveFonts => FontFamilies ?? WysiwygDefaults.Fonts;
    private IEnumerable<string> EffectiveColors => ColorPalette ?? WysiwygDefaults.Colors;
    private IEnumerable<int> EffectiveSizes => FontSizes ?? WysiwygDefaults.Sizes;
    private string _currentFont = "Helvetica";
    private int _currentFontSize = 16;

    #endregion

    #region Image parameters

    [Parameter] public long MaxImageBytes { get; set; } = 5 * 1024 * 1024;

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();

        // An app can register its own IHtmlSanitizer to change what content is allowed.
        _sanitizer = ServiceProvider.GetService<IHtmlSanitizer>() ?? WysiwygHtmlSanitizer.Default;
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();

        // A read-only editor shows its content, not the HTML source, so the code view closes. What was typed there is
        // applied, unless the same parameters bring other content.
        var typedSource = ReadOnly && _codeView && _codeHtml != _appliedCodeHtml ? _codeHtml : null;
        if (ReadOnly)
        {
            _codeView = false;
        }

        // A popover offers commands, so it closes when the editor stops taking them.
        if (!IsInteractive)
        {
            _openPopover = null;
        }

        // Without its button there is no way out of fullscreen, and a read-only editor has no toolbar.
        if (ReadOnly || !ShowFullscreenButton)
        {
            _fullscreen = false;
        }

        if (!string.Equals(Content, _lastContent, StringComparison.Ordinal))
        {
            _lastContent = Content;

            if (await ShowNewContentAsync())
            {
                return;
            }
        }

        if (typedSource is not null)
        {
            try
            {
                await SetContentAsync(typedSource);
            }
            catch (JSException ex)
            {
                Logger?.Error(ex, ex.Message);
            }
            catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
            {
                // The circuit or the module is gone, so there is no surface left to write to.
            }
        }
    }

    // Returns whether the Content parameter replaced what the editor holds.
    private async Task<bool> ShowNewContentAsync()
    {
        // A Content that is already the editor's HTML (the parent echoing a ContentChanged value) writes nothing.
        if (string.Equals(Content, _html, StringComparison.Ordinal))
        {
            return false;
        }

        _html = Sanitize(Content);

        // An open code view shows the new content, so leaving it doesn't bring the old source back.
        ShowSource(_html ?? string.Empty);

        // Before start-up completes, the start-up loop writes _html.
        await TryCallAsync("setHtml", _html ?? string.Empty);

        return true;
    }

    // For calls that a render brings about, which must not fail it.
    private async Task TryCallAsync(string identifier, params object?[] args)
    {
        if (_jsModule is null)
        {
            return;
        }

        try
        {
            await _jsModule.InvokeVoidAsync(identifier, [_surfaceRef, .. args]);
        }
        catch (JSException ex)
        {
            Logger?.Error(ex, ex.Message);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
        {
            // The circuit or the module is gone, and the surface with it.
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (JsRuntime is null)
        {
            return;
        }

        if (firstRender)
        {
            await StartEditorAsync(JsRuntime);
        }

        await KeepOpenPopoverInWindowAsync();

        if (_jsModule is not null && _pageLocked != _fullscreen)
        {
            _pageLocked = _fullscreen;
            await TryCallAsync("toggleFullscreen", _fullscreen);
        }

        var jsRuntime = JsRuntime;

        // Popovers close on outside clicks, so listen only while one is open.
        await _outsideClick.SyncAsync(
            () => _openPopover is not null,
            () => jsRuntime.InvokeVoidAsync(JsInteropConstants.REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id, _dotNetRef, nameof(HandleOutsideClick)),
            () => jsRuntime.InvokeVoidAsync(JsInteropConstants.UN_REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id));
    }

    /// <summary>
    ///     Imports the script, connects the surface and writes the editor's HTML to it. The surface renders empty, so the module is
    ///     published to <see cref="_jsModule" /> only at the end, once the surface holds the HTML.
    /// </summary>
    private async Task StartEditorAsync(IJSRuntime jsRuntime)
    {
        var module = await jsRuntime.InvokeAsync<IJSObjectReference>("import", JS_MODULE_PATH);

        if (_disposed)
        {
            return;
        }

        _importedModule = module;
        _dotNetRef = DotNetObjectReference.Create(this);
        _contentReceiver = DotNetObjectReference.Create(new TextReceiver(ReceiveContentAsync));
        _sourceReceiver = DotNetObjectReference.Create(new TextReceiver(ReceiveSourceAsync));
        await module.InvokeVoidAsync("initialize", _surfaceRef, _dotNetRef, _contentReceiver, _sourceReceiver);

        // SetContentAsync or the parent can change the HTML while a call is in flight, so write until the surface holds the latest.
        var written = string.Empty;

        while (!_disposed && !string.Equals(written, _html ?? string.Empty, StringComparison.Ordinal))
        {
            written = _html ?? string.Empty;
            await module.InvokeVoidAsync("setHtml", _surfaceRef, written);
        }

        if (!_disposed)
        {
            _jsModule = module;
        }
    }

    private async Task KeepOpenPopoverInWindowAsync()
    {
        if (_openPopover == _placedPopover)
        {
            return;
        }

        _placedPopover = _openPopover;

        if (_openPopover is not null)
        {
            await TryCallAsync("keepPopoverInWindow");
        }
    }

    private bool IsInteractive => !ReadOnly && !Disabled;

    // The formatting commands work on the surface, which the code view hides.
    private bool CanFormat => IsInteractive && !_codeView;

    private void TogglePopover(string name)
    {
        _openPopover = _openPopover == name || !CanFormat ? null : name;
    }

    private bool IsPopoverOpen(string name) => _openPopover == name;

    [JSInvokable]
    public void HandleOutsideClick(string clickedId)
    {
        try
        {
            if (clickedId != Id)
            {
                _openPopover = null;
                StateHasChanged();
            }
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    #region Public API

    /// <summary>Returns the editor's current HTML, sanitized. While the code view is open, that is the HTML in it.</summary>
    public async Task<string> GetContentAsync()
    {
        // The surface gets the source only when the code view is left.
        if (_codeView)
        {
            if (_jsModule is not null)
            {
                await _jsModule.InvokeVoidAsync("reportSource", _surfaceRef);
            }

            return Sanitize(_codeHtml) ?? string.Empty;
        }

        if (_jsModule is null) return _html ?? string.Empty;
        return Sanitize(await ReadAsync(_jsModule, "getHtml")) ?? throw new InvalidOperationException(ContentTooLarge);
    }

    public async Task<string> GetTextAsync()
    {
        if (_jsModule is null) return string.Empty;
        return await ReadAsync(_jsModule, "getText") ?? throw new InvalidOperationException(ContentTooLarge);
    }

    /// <summary>Replaces the editor's content. The HTML is sanitized before it reaches the page.</summary>
    public async Task SetContentAsync(string? html)
    {
        var safeHtml = Sanitize(html) ?? string.Empty;
        ShowSource(safeHtml);

        // A call from code renders nothing by itself, and the source on screen is part of this component's render.
        if (_codeView)
        {
            await InvokeAsync(StateHasChanged);
        }

        if (_jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync("setHtml", _surfaceRef, safeHtml);
        }
        await RaiseContentChangedAsync(safeHtml);
    }

    public Task ClearAsync() => SetContentAsync(string.Empty);

    public async Task FocusAsync()
    {
        if (_jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync("focus", _surfaceRef);
        }
    }

    public async Task RefreshAsync()
    {
        var html = RefreshContentProvider is null
            ? string.Empty
            : await RefreshContentProvider.Invoke() ?? string.Empty;

        await SetContentAsync(html);
    }

    #endregion

    #region Internal helpers

    private static readonly string ContentTooLarge =
        $"WysiwygEditor: the content is over {TextReceiver.MAX_BYTES / (1024 * 1024)} MB and can't be read.";

    /// <summary>
    ///     Calls a function of the script that sends a text to the receiver it is given as its last argument. Returns
    ///     that text, or null for one that is too large.
    /// </summary>
    private async Task<string?> ReadAsync(IJSObjectReference module, string identifier, params object?[] args)
    {
        string? text = string.Empty;
        using var receiver = DotNetObjectReference.Create(new TextReceiver(received =>
        {
            text = received;
            return Task.CompletedTask;
        }));

        await module.InvokeVoidAsync(identifier, [_surfaceRef, .. args, receiver]);
        return text;
    }

    // Runs a toolbar command on the surface and takes over the content it leaves.
    private async Task RunCommandAsync(string identifier, params object?[] args)
    {
        if (_jsModule is null || !CanFormat) return;
        await ReceiveContentAsync(await ReadAsync(_jsModule, identifier, args));
    }

    private async Task ReceiveContentAsync(string? html)
    {
        if (html is null)
        {
            Logger?.Error(ContentTooLarge);
            return;
        }

        await OnEditorBlurAsync(html);
    }

    private Task ReceiveSourceAsync(string? html)
    {
        if (html is null)
        {
            Logger?.Error(ContentTooLarge);
        }
        else if (_codeView)
        {
            _codeHtml = html;
        }

        return Task.CompletedTask;
    }

    // Puts HTML into the code view, in place of what the user has typed there.
    private void ShowSource(string html)
    {
        // Rendering the same source again changes nothing on the page, so a typed one is replaced with its textarea.
        if (html == _appliedCodeHtml && html != _codeHtml)
        {
            _codeAreaKey++;
        }

        _codeHtml = html;
        _appliedCodeHtml = html;
    }

    private string? Sanitize(string? html) => string.IsNullOrEmpty(html) ? html : _sanitizer.Sanitize(html);

    private async Task RaiseContentChangedAsync(string? html)
    {
        if (string.Equals(_html, html, StringComparison.Ordinal))
        {
            return;
        }

        _html = html;
        if (ContentChanged.HasDelegate)
        {
            await ContentChanged.InvokeAsync(html);
        }
    }

    /// <summary>
    ///     Returns pasted or dropped HTML sanitized. The editor's script calls this before it inserts the HTML, so the
    ///     editor never shows what it would not save.
    /// </summary>
    [JSInvokable]
    public async Task<string> SanitizeInsertedHtmlAsync(IJSStreamReference html)
    {
        try
        {
            // A stream, because a Blazor Server message is too small for a large paste.
            await using var stream = await html.OpenReadStreamAsync(MAX_INSERTED_HTML_BYTES);
            using var reader = new StreamReader(stream);
            return Sanitize(await reader.ReadToEndAsync()) ?? string.Empty;
        }
        catch (Exception ex)
        {
            // The script inserts the plain text instead.
            Logger?.Error(ex, "WysiwygEditor: failed to sanitize pasted or dropped HTML.");
            throw;
        }
        finally
        {
            await html.DisposeAsync();
        }
    }

    /// <summary>Takes over HTML read from the surface, such as when focus leaves it, and raises <see cref="ContentChanged" />.</summary>
    public async Task OnEditorBlurAsync(string html)
    {
        // Until start-up has written the HTML, the surface is empty and does not hold the content.
        if (_jsModule is null)
        {
            return;
        }

        // Content read back from the page is sanitized too, so the app never receives unsafe HTML to store.
        await RaiseContentChangedAsync(Sanitize(html));
    }

    private async Task HandleSaveClickAsync()
    {
        if (!IsInteractive) return;

        // Saving applies what the code view holds, so the surface and the source show what was saved.
        if (_codeView)
        {
            await SetContentAsync(_codeHtml);
        }

        var html = await GetContentAsync();
        await RaiseContentChangedAsync(html);
        if (OnSave.HasDelegate)
        {
            await OnSave.InvokeAsync(html);
        }
    }

    // Guards the toolbar button only; the public RefreshAsync stays host-callable.
    private Task HandleRefreshClickAsync() => IsInteractive ? RefreshAsync() : Task.CompletedTask;

    private void CloseLinkPopover()
    {
        _linkUrl = string.Empty;
        _linkText = string.Empty;
        _openPopover = null;
    }

    // Reset the grid highlight each time the table popover is opened or closed.
    private void ToggleTablePopover()
    {
        _tableHoverRows = 0;
        _tableHoverCols = 0;
        TogglePopover("table");
    }

    private async Task ToggleCodeViewAsync()
    {
        if (!IsInteractive) return;

        if (!_codeView)
        {
            ShowSource(await GetContentAsync());

            // ReadOnly can be switched on while the surface is read.
            _codeView = !ReadOnly;
            _openPopover = null;
        }
        else
        {
            _codeView = false;
            await SetContentAsync(_codeHtml);
        }
    }

    // A disabled editor can leave fullscreen, or the user couldn't get back to the page. It can't go there.
    private void ToggleFullscreen() => _fullscreen = !_fullscreen && IsInteractive;

    private Task ExecAsync(string command) => RunCommandAsync("exec", command);

    private Task ApplyBlockStyleAsync(string tag)
    {
        _openPopover = null;
        return RunCommandAsync("formatBlock", tag);
    }

    private Task ExecFromPopoverAsync(string command)
    {
        _openPopover = null;
        return ExecAsync(command);
    }

    private Task ApplyFontAsync(string font)
    {
        _openPopover = null;
        _currentFont = font;
        return RunCommandAsync("setFontName", font);
    }

    private Task ApplyFontSizeAsync(int px)
    {
        _openPopover = null;
        _currentFontSize = px;
        return RunCommandAsync("setFontSize", $"{px}px");
    }

    private Task ApplyForeColorAsync(string color)
    {
        _openPopover = null;
        return RunCommandAsync("setForeColor", color);
    }

    private Task ApplyBackColorAsync(string color)
    {
        _openPopover = null;
        return RunCommandAsync("setBackColor", color);
    }

    private async Task InsertLinkAsync()
    {
        _openPopover = null;
        if (_jsModule is null || !CanFormat || string.IsNullOrWhiteSpace(_linkUrl) || !IsSafeLinkUrl(_linkUrl)) return;
        await RunCommandAsync("insertLink", _linkUrl, _linkText);
        _linkUrl = string.Empty;
        _linkText = string.Empty;
    }

    private static readonly string[] AllowedLinkSchemes = ["http", "https", "mailto", "tel"];

    /// <summary>
    ///     Allows http(s), mailto and tel links plus scheme-less (relative) URLs, and refuses script schemes
    ///     such as <c>javascript:</c>. Browsers ignore whitespace and control characters inside a scheme
    ///     ("java\tscript:"), so those are removed before the scheme is read.
    /// </summary>
    private static bool IsSafeLinkUrl(string url)
    {
        var compact = string.Concat(url.Where(c => c > ' '));
        var colon = compact.IndexOf(':');

        if (colon < 0)
        {
            return true;
        }

        // A colon after a path, query or fragment starts ("/a:b", "#x:y") is not a scheme.
        var pathStart = compact.IndexOfAny(['/', '?', '#']);

        if (pathStart >= 0 && pathStart < colon)
        {
            return true;
        }

        return AllowedLinkSchemes.Contains(compact[..colon], StringComparer.OrdinalIgnoreCase);
    }

    private void HoverTableCell(int rows, int cols)
    {
        _tableHoverRows = rows;
        _tableHoverCols = cols;
    }

    private Task InsertTableAsync(int rows, int cols)
    {
        _openPopover = null;
        return RunCommandAsync("insertTable", rows, cols);
    }

    private async Task HandleImageSelectedAsync(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null || _jsModule is null || !CanFormat) return;
        if (file.Size > MaxImageBytes) return;

        try
        {
            await using var stream = file.OpenReadStream(MaxImageBytes);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var base64 = Convert.ToBase64String(ms.ToArray());
            var dataUrl = $"data:{file.ContentType};base64,{base64}";

            await RunCommandAsync("insertImage", dataUrl);
        }
        catch (IOException ex)
        {
            Logger?.Error(ex, "WysiwygEditor: failed to read selected image.");
        }
    }

    #endregion

    public async ValueTask DisposeAsync()
    {
        _disposed = true;

        try
        {
            if (JsRuntime is not null && _outsideClick.IsAttached)
            {
                await JsRuntime.InvokeVoidAsync(JsInteropConstants.UN_REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id);
            }
        }
        catch (JSDisconnectedException) { /* circuit gone */ }

        // Also when start-up was cut short and never published the module.
        if (_importedModule is not null)
        {
            try
            {
                await _importedModule.InvokeVoidAsync("dispose", _surfaceRef);
                await _importedModule.DisposeAsync();
            }
            catch (JSDisconnectedException) { /* circuit gone */ }
        }

        _dotNetRef?.Dispose();
        _contentReceiver?.Dispose();
        _sourceReceiver?.Dispose();
    }
}
