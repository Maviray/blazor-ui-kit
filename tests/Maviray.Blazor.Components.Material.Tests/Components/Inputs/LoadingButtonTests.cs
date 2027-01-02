using Bunit.Rendering;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     While the OnClick task of a MaviButton or MaviButtonIcon is pending, the button stays enabled and focusable,
///     says it is disabled, and a click on it has no default action, such as submitting a form.
/// </summary>
public class LoadingButtonTests : ComponentTestBase
{
    private const string PREVENT_DEFAULT = "blazor:onclick:preventdefault";

    private readonly TaskCompletionSource _click = new();
    private int _clicks;

    public static TheoryData<Type> Buttons => new(typeof(MaviButton), typeof(MaviButtonIcon));

    private IRenderedComponent<ContainerFragment> RenderButton(Type component, params (string Name, object Value)[] extra) =>
        Render(builder =>
        {
            builder.OpenComponent(0, component);
            builder.AddAttribute(1, nameof(MaviButtonBase.ButtonRole), ButtonRole.Submit);
            builder.AddAttribute(2, nameof(MaviButtonBase.OnClick),
                EventCallback.Factory.Create<MouseClickEventArgs>(this, () =>
                {
                    _clicks++;

                    return _click.Task;
                }));

            foreach (var (name, value) in extra)
            {
                builder.AddAttribute(3, name, value);
            }

            builder.CloseComponent();
        });

    [Theory]
    [MemberData(nameof(Buttons))]
    public void PendingOnClick_BlocksFurtherClicks_AndKeepsTheButtonFocusable(Type component)
    {
        var cut = RenderButton(component);

        cut.Find("button").HasAttribute(PREVENT_DEFAULT).Should().BeFalse();

        cut.Find("button").Click();

        cut.WaitForAssertion(() => cut.Find("button").HasAttribute(PREVENT_DEFAULT).Should().BeTrue());
        var button = cut.Find("button");
        button.GetAttribute("aria-disabled").Should().Be("true");
        button.HasAttribute("disabled").Should().BeFalse();

        button.Click();

        _clicks.Should().Be(1);

        _click.SetResult();

        cut.WaitForAssertion(() => cut.Find("button").HasAttribute(PREVENT_DEFAULT).Should().BeFalse());
        cut.Find("button").HasAttribute("aria-disabled").Should().BeFalse();
    }

    // In WebAssembly the button renders while the browser is still handling the first click, which still has to submit.
    [Theory]
    [MemberData(nameof(Buttons))]
    public void FirstClick_IsNotPreventedWhileItIsDispatched(Type component)
    {
        IRenderedComponent<ContainerFragment>? cut = null;
        bool? prevented = null;
        cut = Render(builder =>
        {
            builder.OpenComponent(0, component);
            builder.AddAttribute(1, nameof(MaviButtonBase.OnClick),
                EventCallback.Factory.Create<MouseClickEventArgs>(this, () =>
                {
                    // ReSharper disable once AccessToModifiedClosure - the handler runs after the render that assigns cut
                    prevented = cut!.Find("button").HasAttribute(PREVENT_DEFAULT);

                    return _click.Task;
                }));
            builder.CloseComponent();
        });

        cut.Find("button").Click();

        prevented.Should().BeFalse();
        _click.SetResult();
    }

    [Theory]
    [MemberData(nameof(Buttons))]
    public void OwnAttributes_AreKept_BeforeDuringAndAfterAClick(Type component)
    {
        var cut = RenderButton(component, ("aria-disabled", "true"), ("__internal_preventDefault_onclick", true));

        void ShouldHaveThem()
        {
            cut.Find("button").GetAttribute("aria-disabled").Should().Be("true");
            cut.Find("button").HasAttribute(PREVENT_DEFAULT).Should().BeTrue();
        }

        ShouldHaveThem();
        cut.Find("button").Click();
        ShouldHaveThem();
        _click.SetResult();
        cut.WaitForAssertion(ShouldHaveThem);
    }
}
