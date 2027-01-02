using System.Linq.Expressions;
using System.Reflection;
using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Material.Components;
using Maviray.Blazor.Components.Material.Components.DataDisplay;
using Maviray.Blazor.Components.Material.Components.ErrorHandlers;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Components.Tables;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests.Components;

/// <summary>
///     Every component the library exports puts its <c>Id</c> on its element: the app's own, or a generated one while the
///     app's is null or blank.
/// </summary>
public class ComponentIdTests : ComponentTestBase
{
    private const string ID = "marker-id";

    // An error handler shows its content without an element of its own, and the shell is a part of the fields.
    private static readonly Type[] WithoutAnId = [typeof(MaviErrorHandler), typeof(MaviFieldShell<>)];

    // A field keeps the id on its control, which its label points at, and this table on its table element.
    private static readonly Type[] WithTheIdInside =
    [
        typeof(MaviInputString), typeof(MaviInputNumber<int>), typeof(MaviInputDate<DateTime>), typeof(MaviTextArea),
        typeof(MaviDropdown<string, string>), typeof(MaviMultiSelect<string, string>), typeof(MaviAutoComplete<string>),
        typeof(MaviCheckbox), typeof(MaviSwitch), typeof(MaviSlider), typeof(MaviRadioGroupItem<string>),
        typeof(MaviInMemoryTable)
    ];

    public ComponentIdTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<ICircuitStateService, CircuitStateService>();
    }

    // A base class draws nothing, so it doesn't declare BuildRenderTree.
    private static IEnumerable<Type> ComponentTypes => new[] { typeof(MaviComponentBase).Assembly, typeof(MaviBadge).Assembly }
        .SelectMany(assembly => assembly.GetExportedTypes())
        .Where(type => !type.IsAbstract && typeof(ComponentBase).IsAssignableFrom(type))
        .Where(type => type.GetMethod("BuildRenderTree", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is not null)
        .Except(WithoutAnId)
        .Select(Close);

    public static TheoryData<Type> Components => [.. ComponentTypes];

    public static MatrixTheoryData<Type, string?> ComponentsWithBlankIds => new(ComponentTypes, [null, "", " "]);

    [Theory]
    [MemberData(nameof(Components))]
    public async Task CustomId_IsOnTheComponent(Type componentType)
    {
        var (cut, _) = await RenderAsync(componentType, 1, ID);

        var element = cut.FindAll($"[id='{ID}']").Should().ContainSingle().Which;

        if (!WithTheIdInside.Contains(componentType))
        {
            var root = componentType == typeof(MaviAccordionItem) ? element.ParentElement! : element;
            root.ParentElement!.TagName.Should().Be("BODY");
        }
    }

    [Theory]
    [MemberData(nameof(ComponentsWithBlankIds))]
    public async Task BlankId_CountsAsNotSet(Type componentType, string? blank)
    {
        var (cut, components) = await RenderAsync(componentType, 1, blank);

        var ids = Ids(cut);
        ids.Should().Contain(IdOf(components[0]));
        ids.Should().NotContain(id => string.IsNullOrWhiteSpace(id) || id.StartsWith('-') || id.EndsWith('-'));
    }

    [Theory]
    [MemberData(nameof(Components))]
    public async Task TwoWithoutAnId_ShareNoId(Type componentType)
    {
        var (cut, components) = await RenderAsync(componentType, 2);

        Ids(cut).Should().OnlyHaveUniqueItems().And.Contain(components.Select(IdOf));
    }

    // One component for each place that declares Id.
    [Theory]
    [InlineData(typeof(MaviBadge))]
    [InlineData(typeof(MaviSlider))]
    [InlineData(typeof(MaviCheckbox))]
    [InlineData(typeof(MaviLink))]
    public async Task GeneratedId_StaysTheSame(Type componentType)
    {
        var (_, components) = await RenderAsync(componentType, 1);
        var component = components[0];
        var id = componentType.GetProperty("Id")!;
        var generated = IdOf(component);

        id.SetValue(component, ID);
        IdOf(component).Should().Be(ID);

        id.SetValue(component, null);
        IdOf(component).Should().Be(generated);
    }

    [Fact]
    public void RadioGroup_WithABlankId_IsStillOneGroup()
    {
        var cut = Render<MaviRadioGroup<string>>(p => p
            .Add(x => x.Id, "")
            .AddChildContent<MaviRadioGroupItem<string>>(item => item.Add(x => x.OptionValue, "a"))
            .AddChildContent<MaviRadioGroupItem<string>>(item => item.Add(x => x.OptionValue, "b")));

        cut.FindAll("input[type=radio]").Select(radio => radio.GetAttribute("name")).Distinct()
            .Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();
    }

    private static Type Close(Type type)
    {
        if (!type.IsGenericTypeDefinition)
        {
            return type;
        }

        var argument = type == typeof(MaviInputNumber<>) ? typeof(int)
            : type == typeof(MaviInputDate<>) ? typeof(DateTime)
            : typeof(string);

        return type.MakeGenericType([.. type.GetGenericArguments().Select(_ => argument)]);
    }

    private static string? IdOf(object component) => (string?)component.GetType().GetProperty("Id")?.GetValue(component);

    private static List<string?> Ids(IRenderedComponent<Bunit.Rendering.ContainerFragment> cut) =>
        [.. cut.FindAll("[id]").Select(element => element.Id)];

    // Without an id argument the Id parameter isn't set at all.
    private async Task<(IRenderedComponent<Bunit.Rendering.ContainerFragment> Cut, List<object> Components)> RenderAsync(
        Type componentType, int count, params string?[] id)
    {
        List<object> components = [];

        var cut = Render(builder =>
        {
            if (componentType == typeof(MaviAccordionItem))
            {
                builder.OpenComponent<MaviAccordion>(0);
                builder.AddAttribute(1, nameof(MaviAccordion.ChildContent), (RenderFragment)AddAll);
                builder.CloseComponent();
                return;
            }

            AddAll(builder);
        });

        // These two draw nothing until they have something to say.
        await cut.InvokeAsync(async () =>
        {
            foreach (var component in components)
            {
                switch (component)
                {
                    case MaviAlert alert:
                        await alert.Display();
                        break;
                    case MaviValidationMessage message:
                        message.Show("Required");
                        break;
                }
            }
        });

        return (cut, components);

        void AddAll(RenderTreeBuilder builder)
        {
            for (var index = 0; index < count; index++)
            {
                builder.OpenRegion(index);
                Add(builder);
                builder.CloseRegion();
            }
        }

        void Add(RenderTreeBuilder builder)
        {
            builder.OpenComponent(0, componentType);

            if (id.Length > 0)
            {
                builder.AddAttribute(1, "Id", id[0]);
            }

            if (componentType.GetProperty("ValueExpression") is { } valueExpression)
            {
                builder.AddAttribute(2, valueExpression.Name, BoundValue(valueExpression));
            }

            builder.AddComponentReferenceCapture(3, components.Add);
            builder.CloseComponent();
        }
    }

    // A field needs the expression that @bind-Value gives it.
    private static LambdaExpression BoundValue(PropertyInfo valueExpression)
    {
        var getter = valueExpression.PropertyType.GetGenericArguments()[0];
        var model = typeof(Model<>).MakeGenericType(getter.GetGenericArguments()[0]);

        return Expression.Lambda(getter, Expression.Property(Expression.Constant(Activator.CreateInstance(model)), nameof(Model<>.Value)));
    }

    private sealed class Model<T>
    {
        public T? Value { get; set; }
    }
}
