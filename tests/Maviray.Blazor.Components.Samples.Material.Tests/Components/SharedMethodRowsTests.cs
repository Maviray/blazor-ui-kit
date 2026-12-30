namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SharedMethodRowsTests
{
    [Fact]
    public void InputRows_FillEveryColumn()
    {
        SharedMethodRows.COLUMNS.Should().Equal("Method", "Description");

        new[] { SharedMethodRows.SET_ERROR, SharedMethodRows.CLEAR_ERROR }
            .Should().OnlyContain(row => row.Count == SharedMethodRows.COLUMNS.Count);
    }
}
