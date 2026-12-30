using System.Reflection;
using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Material.Components.DataDisplay;
using Maviray.Blazor.Components.Material.Components.Inputs;
using Maviray.Blazor.Components.Material.Components.Spinner;
using Microsoft.AspNetCore.Components.Forms;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Components;

public class SharedParameterDescriptionsTests
{
    [Theory]
    [InlineData(typeof(MaviComponentBase))]
    [InlineData(typeof(MaviAttributesComponent))]
    [InlineData(typeof(MaviInputBase<>))]
    [InlineData(typeof(MaviMaterialInputBase<>))]
    [InlineData(typeof(MaviButtonBase))]
    [InlineData(typeof(MaviSpinnerBase))]
    [InlineData(typeof(InputBase<>))]
    public void Shared_CoversEveryBaseParameter(Type baseType)
    {
        var parameters = baseType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(property => property.IsDefined(typeof(ParameterAttribute)))
            .ToList();

        parameters.Should().NotBeEmpty();

        foreach (var property in parameters)
        {
            // An override is described where the parameter is first declared, and the binding is one row.
            var declaringType = property.GetMethod!.GetBaseDefinition().DeclaringType!;
            var rowName = property.Name is "Value" or "ValueChanged" or "ValueExpression" ? "@bind-Value" : property.Name;

            SharedParameterDescriptions.Find(declaringType, rowName)
                .Should().NotBeNullOrWhiteSpace($"{declaringType.Name}.{rowName} is shared");
        }
    }

    [Theory]
    [InlineData(typeof(MaviInputBase<>), "Class")]
    [InlineData(typeof(InputBase<>), "DisplayName")]
    public void ParameterNoInputUses_SaysSo(Type declaringType, string rowName) =>
        SharedParameterDescriptions.Find(declaringType, rowName).Should().Be(SharedParameterDescriptions.NO_EFFECT);

    [Fact]
    public void ConstructedGenericType_FindsTheSameText() =>
        SharedParameterDescriptions.Find(typeof(MaviInputBase<string>), "Label")
            .Should().NotBeNull().And.Be(SharedParameterDescriptions.Find(typeof(MaviInputBase<>), "Label"));

    [Fact]
    public void Shared_IgnoresOwnParameters()
    {
        var rows = ParameterReader.Read(typeof(MaviSlider));

        rows.Single(row => row.Name == "Disabled").Description.Should().BeNull();
        rows.Single(row => row.Name == "Id").Description.Should().NotBeNull("an override keeps the shared text");
    }

    [Fact]
    public void PageDescription_WinsOverShared()
    {
        var descriptions = new Dictionary<string, string> { ["Class"] = "Classes for the badge." };

        var rows = ParameterReader.Read(typeof(MaviBadge), descriptions);

        rows.Single(row => row.Name == "Class").Description.Should().Be("Classes for the badge.");
        rows.Single(row => row.Name == "Style").Description
            .Should().Be(SharedParameterDescriptions.Find(typeof(MaviComponentBase), "Style"));
    }
}
