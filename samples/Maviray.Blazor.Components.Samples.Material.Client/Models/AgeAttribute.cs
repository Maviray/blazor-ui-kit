using System.ComponentModel.DataAnnotations;

namespace Maviray.Blazor.Components.Samples.Material.Client.Models;

/// <summary>Accepts a birth date that gives an age between two limits today. <see cref="RangeAttribute" /> can't: its limits are fixed.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AgeAttribute(int minimum, int maximum) : ValidationAttribute
{
    public int Minimum { get; } = minimum;

    public int Maximum { get; } = maximum;

    public override bool IsValid(object? value) =>
        value is not DateTime birthDate
        || (birthDate.Date >= DateTime.Today.AddYears(-Maximum) && birthDate.Date <= DateTime.Today.AddYears(-Minimum));
}
