using System.Linq.Expressions;
using Bunit.Rendering;
using Maviray.Blazor.Components.Material.Components;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     Every input renders the app's <c>Class</c> once, on its outermost element, and its <c>Style</c> once.
/// </summary>
public class InputClassAndStyleTests : ComponentTestBase
{
    private const string CLASS = "marker-class";
    private const string STYLE = "outline-width: 7px";

    public InputClassAndStyleTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<Type> Inputs =>
    [
        typeof(MaviInputString), typeof(MaviTextArea), typeof(MaviInputNumber<int>), typeof(MaviInputDate<DateTime?>),
        typeof(MaviDropdown<string, string>), typeof(MaviMultiSelect<string, string>), typeof(MaviAutoComplete<string>),
        typeof(MaviCheckbox), typeof(MaviSwitch)
    ];

    [Theory]
    [MemberData(nameof(Inputs))]
    public void Class_IsRenderedOnceOnTheOuterElement(Type inputType)
    {
        var cut = RenderInput(inputType);

        cut.Find($".{CLASS}").ParentElement!.TagName.Should().Be("BODY", "the class is on the outermost element");
        cut.FindAll($".{CLASS}").Should().ContainSingle();
    }

    [Theory]
    [MemberData(nameof(Inputs))]
    public void Style_IsRenderedOnce(Type inputType)
    {
        var cut = RenderInput(inputType);

        cut.FindAll($"[style*='{STYLE}']").Should().ContainSingle();
    }

    private IRenderedComponent<ContainerFragment> RenderInput(Type inputType) =>
        Render(builder =>
        {
            builder.OpenComponent(0, inputType);
            builder.AddAttribute(1, nameof(MaviInputString.Class), CLASS);
            builder.AddAttribute(2, nameof(MaviInputString.Style), STYLE);
            builder.AddAttribute(3, nameof(MaviInputString.ValueExpression), ValueExpressionFor(inputType));
            builder.CloseComponent();
        });

    private static object ValueExpressionFor(Type inputType)
    {
        var model = new Model();

        if (inputType == typeof(MaviInputNumber<int>))
        {
            return (Expression<Func<int>>)(() => model.Number);
        }

        if (inputType == typeof(MaviInputDate<DateTime?>))
        {
            return (Expression<Func<DateTime?>>)(() => model.Date);
        }

        if (inputType == typeof(MaviMultiSelect<string, string>))
        {
            return (Expression<Func<List<string>?>>)(() => model.Texts);
        }

        if (inputType == typeof(MaviCheckbox) || inputType == typeof(MaviSwitch))
        {
            return (Expression<Func<bool>>)(() => model.Flag);
        }

        return (Expression<Func<string?>>)(() => model.Text);
    }

    private sealed class Model
    {
        public string? Text { get; set; }
        public int Number { get; set; }
        public DateTime? Date { get; set; }
        public List<string>? Texts { get; set; }
        public bool Flag { get; set; }
    }
}
