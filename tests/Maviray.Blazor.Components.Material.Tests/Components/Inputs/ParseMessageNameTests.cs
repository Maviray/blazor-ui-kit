using System.Linq.Expressions;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     A field's parse message names it by <c>DisplayName</c>, else by its label, else by the model property.
/// </summary>
public class ParseMessageNameTests : ComponentTestBase
{
    private readonly Model _model = new();
    private readonly EditContext _editContext;

    public ParseMessageNameTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _editContext = new(_model);
    }

    [Theory]
    [InlineData("Quantity", "Amount", "Quantity")]
    [InlineData(null, "Amount", "Amount")]
    [InlineData(null, null, "Item Count")]
    public void NumberField_NamesItself(string? displayName, string? label, string expected)
    {
        var cut = Render<MaviInputNumber<int>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.ItemCount)
            .Add(x => x.ValueExpression, () => _model.ItemCount)
            .Add(x => x.DisplayName, displayName)
            .Add(x => x.Label, label!));

        cut.Find("input").Change("abc");

        _editContext.GetValidationMessages().Should().Equal($"The {expected} field must be a valid integer.");
    }

    [Theory]
    [InlineData("Deadline", "Due", "Deadline")]
    [InlineData(null, "Due", "Due")]
    [InlineData(null, null, "Ship Date")]
    public void DateField_NamesItself(string? displayName, string? label, string expected)
    {
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.ShipDate)
            .Add(x => x.ValueExpression, () => _model.ShipDate)
            .Add(x => x.DisplayName, displayName)
            .Add(x => x.Label, label!));

        cut.Find("input").Change("abc");

        _editContext.GetValidationMessages().Should().Equal($"The {expected} field must be a valid date.");
    }

    // A checkbox binds what its box says, so only a derived component hands it text to parse.
    [Theory]
    [InlineData("Terms", "I agree", "Terms")]
    [InlineData(null, "I agree", "I agree")]
    [InlineData(null, null, "Agreed")]
    public async Task Checkbox_NamesItself(string? displayName, string? label, string expected)
    {
        Expression<Func<bool>> agreed = () => _model.Agreed;
        var cut = Render<ParsingCheckbox>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.ValueExpression, agreed)
            .Add(x => x.DisplayName, displayName)
            .Add(x => x.Label, label!));

        await cut.InvokeAsync(() => cut.Instance.Parse("abc"));

        _editContext.GetValidationMessages().Should().Equal($"The {expected} field must be a valid boolean.");
    }

    // ReSharper disable once ClassNeverInstantiated.Local - the renderer creates it
    private sealed class ParsingCheckbox : MaviCheckbox
    {
        public void Parse(string text) => CurrentValueAsString = text;
    }

    private sealed class Model
    {
        public int ItemCount { get; set; }
        public DateTime? ShipDate { get; set; }
        public bool Agreed { get; set; }
    }
}
