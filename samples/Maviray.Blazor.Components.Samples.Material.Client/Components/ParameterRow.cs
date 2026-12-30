namespace Maviray.Blazor.Components.Samples.Material.Client.Components;

/// <summary>
///     One row of a parameter table: a parameter of a component, or a property of a related type.
/// </summary>
public sealed record ParameterRow(string Name, string Type, string Default, bool Required, string? Description);
