using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.DataDisplay.Icons;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Toastr = Maviray.Blazor.Components.Material.Components.Feedback.MaviToastr;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

public class MaviToastrTests : ComponentTestBase
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(5);

    private readonly List<string> _closed = [];
    private readonly FakeTimeProvider _time = new();

    public MaviToastrTests()
    {
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void Toast_ClosesAfterItsDuration()
    {
        RenderToastr(Toast("t1"));

        _time.Advance(Duration);

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void Toast_WithoutDuration_NeverCloses()
    {
        RenderToastr(new MaviToastNotification("t1", "Saved", "All good"));

        _time.Advance(TimeSpan.FromHours(1));

        _closed.Should().BeEmpty();
    }

    [Fact]
    public void Hover_PausesTimer()
    {
        var cut = RenderToastr(Toast("t1"));

        _time.Advance(TimeSpan.FromSeconds(3));
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));
        _closed.Should().BeEmpty();

        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(2));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void FocusInside_PausesTimer()
    {
        var cut = RenderToastr(Toast("t1"));

        _time.Advance(TimeSpan.FromSeconds(3));
        ToastElement(cut, "t1").TriggerEvent("onfocusin", new FocusEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));
        _closed.Should().BeEmpty();

        ToastElement(cut, "t1").TriggerEvent("onfocusout", new FocusEventArgs());
        _time.Advance(TimeSpan.FromSeconds(2));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void FocusThenHoverEnds_StaysPausedWhileFocused()
    {
        var cut = RenderToastr(Toast("t1"));

        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onfocusin", new FocusEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));

        _closed.Should().BeEmpty();
        cut.Find(".mavi-toast-progress").ClassList.Should().Contain("[animation-play-state:paused]");
    }

    [Fact]
    public void HoverThenFocusEnds_StaysPausedWhileHovered()
    {
        var cut = RenderToastr(Toast("t1"));

        ToastElement(cut, "t1").TriggerEvent("onfocusin", new FocusEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onfocusout", new FocusEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));

        _closed.Should().BeEmpty();

        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(Duration);

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void Resumed_ToastKeepsOnlyItsRemainingTime()
    {
        var cut = RenderToastr(Toast("t1"));

        _time.Advance(TimeSpan.FromSeconds(3));
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(1));
        _closed.Should().BeEmpty();

        _time.Advance(TimeSpan.FromSeconds(1));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void PausedToast_PausesProgressBar()
    {
        var cut = RenderToastr(Toast("t1"));
        cut.Find(".mavi-toast-progress").ClassList.Should().NotContain("[animation-play-state:paused]");

        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());

        cut.Find(".mavi-toast-progress").ClassList.Should().Contain("[animation-play-state:paused]");

        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());

        cut.Find(".mavi-toast-progress").ClassList.Should().NotContain("[animation-play-state:paused]");
    }

    [Fact]
    public void HiddenToast_StartsTimerWhenShown()
    {
        var first = Toast("t1") with { CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 1, TimeSpan.Zero) };
        var second = Toast("t2") with { CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) };
        var cut = RenderToastr(maxVisible: 1, first, second);

        _time.Advance(Duration);
        WaitForAssertion(() => _closed.Should().Equal("t1"));

        cut.Render(p => p.Add(x => x.Notifications, [second]));
        _time.Advance(TimeSpan.FromSeconds(4));
        _closed.Should().Equal("t1");

        _time.Advance(TimeSpan.FromSeconds(1));

        WaitForAssertion(() => _closed.Should().Equal("t1", "t2"));
    }

    [Fact]
    public void UndatedToasts_AddedTogether_KeepTheirPlacesAcrossRenders()
    {
        MaviToastNotification[] toasts = [Undated("z"), Undated("a"), Undated("m")];
        var cut = RenderToastr(toasts);

        for (var render = 0; render < 500; render++)
        {
            cut.Render(p => p.Add(x => x.Notifications, toasts.ToArray()));

            ShownIds(cut).Should().Equal("m", "a", "z");
        }
    }

    [Theory]
    [InlineData(true, "a", "b")]
    [InlineData(false, "b", "a")]
    public void UndatedToast_AddedLater_IsTheNewer_WhereverTheListHasIt(bool newestOnTop, string first, string second)
    {
        var b = Undated("b");
        var cut = Render<Toastr>(p => p.Add(x => x.Notifications, [b]).Add(x => x.NewestOnTop, newestOnTop));
        _time.Advance(TimeSpan.FromSeconds(1));

        cut.Render(p => p.Add(x => x.Notifications, [Undated("a"), b]));

        ShownIds(cut).Should().Equal(first, second);
    }

    [Fact]
    public void UndatedToasts_KeepTheirOrder_WhenOthersComeAndGo()
    {
        var (c, a) = (Undated("c"), Undated("a"));
        var cut = RenderToastr(c);
        cut.Render(p => p.Add(x => x.Notifications, [c, a]));

        cut.Render(p => p.Add(x => x.Notifications, [a, Undated("b"), c]));
        ShownIds(cut).Should().Equal("b", "a", "c");

        cut.Render(p => p.Add(x => x.Notifications, [a, c]));
        ShownIds(cut).Should().Equal("a", "c");
    }

    // What was remembered about a toast goes with it, so its Id can be used again for a new one.
    [Fact]
    public void UndatedToast_RemovedAndAddedAgain_IsNew()
    {
        var (a, b) = (Undated("a"), Undated("b"));
        var cut = RenderToastr(a);
        cut.Render(p => p.Add(x => x.Notifications, [a, b]));

        cut.Render(p => p.Add(x => x.Notifications, [b]));
        cut.Render(p => p.Add(x => x.Notifications, [a, b]));

        ShownIds(cut).Should().Equal("a", "b");
    }

    [Fact]
    public void UndatedToast_CountsAsCreatedWhenFirstShown()
    {
        var undated = Undated("undated");
        var cut = RenderToastr(undated);
        var later = Undated("later") with { CreatedAt = _time.GetUtcNow() + TimeSpan.FromSeconds(1) };
        var earlier = Undated("earlier") with { CreatedAt = _time.GetUtcNow() - TimeSpan.FromSeconds(1) };
        _time.Advance(TimeSpan.FromMinutes(1));

        cut.Render(p => p.Add(x => x.Notifications, [earlier, undated, later]));

        ShownIds(cut).Should().Equal("later", "undated", "earlier");
    }

    // A bar that runs down promises that the toast will close.
    [Fact]
    public void Toast_ThatIsNotAutoDismissed_HasNoProgressBar()
    {
        var cut = Render<Toastr>(p => p
            .Add(x => x.Notifications, [Toast("t1")])
            .Add(x => x.AutoDismiss, false)
            .Add(x => x.OnClose, EventCallback.Factory.Create<string>(this, id => _closed.Add(id))));

        cut.FindAll(".mavi-toast-progress").Should().BeEmpty();
    }

    [Fact]
    public void Toast_OnAToastrWithoutOnClose_HasNoProgressBar()
    {
        var cut = Render<Toastr>(p => p.Add(x => x.Notifications, [Toast("t1")]));

        cut.FindAll(".mavi-toast-progress").Should().BeEmpty();
    }

    [Fact]
    public void Region_IsNamed_SoItIsALandmark()
    {
        var cut = RenderToastr(Toast("t1"));
        cut.Find("[role=region]").GetAttribute("aria-label").Should().Be("Notifications");

        var translated = Render<Toastr>(p => p.Add(x => x.Notifications, []).Add(x => x.AriaLabel, "Meldungen"));
        translated.Find("[role=region]").GetAttribute("aria-label").Should().Be("Meldungen");
    }

    [Fact]
    public void CloseButton_UsesXMarkIcon()
    {
        var cut = RenderToastr(Toast("t1"));

        var button = cut.Find("[data-toast-id='t1'] button");
        cut.FindComponents<MaviIcon>().Should().ContainSingle().Which.Instance.Name.Should().Be(IconName.XMark);
        button.QuerySelector("svg[data-icon='XMark']")!.GetAttribute("aria-hidden").Should().Be("true", "the icon adds nothing to the button's name");
        button.TextContent.Should().NotContain("✕");
        button.GetAttribute("aria-label").Should().Be("Close notification");
    }

    [Fact]
    public async Task Dispose_WhilePaused_DoesNotCallOnClose()
    {
        var cut = RenderToastr(Toast("t1"));
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());

        await DisposeComponentsAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        _closed.Should().BeEmpty();
    }

    [Fact]
    public async Task Dispose_WhileRunning_DoesNotCallOnClose()
    {
        RenderToastr(Toast("t1"));

        await DisposeComponentsAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        _closed.Should().BeEmpty();
    }

    private static MaviToastNotification Toast(string id) =>
        new(id, "Saved", "All good", Duration: Duration, ShowProgress: true);

    private static MaviToastNotification Undated(string id) => new(id, "Saved", "All good");

    private static IEnumerable<string?> ShownIds(IRenderedComponent<Toastr> cut) =>
        cut.FindAll("[data-toast-id]").Select(toast => toast.GetAttribute("data-toast-id"));

    private static AngleSharp.Dom.IElement ToastElement(IRenderedComponent<Toastr> cut, string id) =>
        cut.Find($"[data-toast-id='{id}']");

    private IRenderedComponent<Toastr> RenderToastr(params MaviToastNotification[] toasts) =>
        RenderToastr(5, toasts);

    private IRenderedComponent<Toastr> RenderToastr(int maxVisible, params MaviToastNotification[] toasts) =>
        Render<Toastr>(p => p
            .Add(x => x.Notifications, toasts)
            .Add(x => x.MaxVisible, maxVisible)
            .Add(x => x.OnClose, EventCallback.Factory.Create<string>(this, id => _closed.Add(id))));
}
