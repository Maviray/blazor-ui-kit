using System.Collections;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace Maviray.Blazor.Components.Samples.Material.Client.Components;

/// <summary>
///     Reads the rows of a parameter table from a type: the parameters of a component, or the settable properties of a
///     related type, with the defaults a new instance has.
/// </summary>
public static class ParameterReader
{
    private const string VALUE = "Value";
    private const string VALUE_CHANGED = "ValueChanged";
    private const string VALUE_EXPRESSION = "ValueExpression";
    private const string BINDING = "@bind-Value";
    private const string NO_DEFAULT = "—";
    private const string GENERATED = "generated";

    public static IReadOnlyList<ParameterRow> Read(Type type, IReadOnlyDictionary<string, string>? descriptions = null)
    {
        // Defaults come from instances, so a generic type is closed with string. Names and types are read from the
        // open type, where TValue keeps its name.
        var closedType = type.IsGenericTypeDefinition
            ? type.MakeGenericType([.. type.GetGenericArguments().Select(_ => typeof(string))])
            : type;
        var constructor = closedType.GetConstructors().MinBy(candidate => candidate.GetParameters().Length)!;

        // Two instances, so that a generated value shows as one that differs between them.
        var first = Create(constructor);
        var second = Create(constructor);
        var closedProperties = closedType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        var properties = Properties(type);
        var isBound = properties.Any(property => property.Name == VALUE) &&
                      properties.Any(property => property.Name == VALUE_CHANGED);
        var nullability = new NullabilityInfoContext();
        var rows = new List<ParameterRow>();

        foreach (var property in properties)
        {
            if (isBound && property.Name is VALUE_CHANGED or VALUE_EXPRESSION)
            {
                continue;
            }

            var name = isBound && property.Name == VALUE ? BINDING : property.Name;
            var closedProperty = closedProperties.First(candidate => candidate.HasSameMetadataDefinitionAs(property));
            var declaringType = property.GetMethod!.GetBaseDefinition().DeclaringType!;

            // The binding leads the table, as the parameter most pages set first.
            rows.Insert(name == BINDING ? 0 : rows.Count, new ParameterRow(
                name,
                TypeNameFormatter.Format(nullability.Create(property)),
                Default(closedProperty.GetValue(first), closedProperty.GetValue(second)),
                IsRequired(property, constructor),
                descriptions?.GetValueOrDefault(name) ?? SharedParameterDescriptions.Find(declaringType, name)));
        }

        return rows;
    }

    // The type's own properties first, then each base class's, each in the order of its source.
    private static List<PropertyInfo> Properties(Type type)
    {
        var isComponent = typeof(IComponent).IsAssignableFrom(type);

        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => isComponent
                ? property.IsDefined(typeof(ParameterAttribute))
                : property.SetMethod is { IsPublic: true })
            .OrderBy(property => Distance(type, property.GetMethod!.GetBaseDefinition().DeclaringType!))
            .ThenBy(property => property.MetadataToken)
            // A property that hides a base one comes first, and is the one a page sets.
            .DistinctBy(property => property.Name)
            .ToList();
    }

    private static int Distance(Type type, Type declaringType)
    {
        var distance = 0;

        for (var current = type;
             current is not null && !current.HasSameMetadataDefinitionAs(declaringType);
             current = current.BaseType)
        {
            distance++;
        }

        return distance;
    }

    private static object Create(ConstructorInfo constructor) =>
        constructor.Invoke([.. constructor.GetParameters().Select(parameter => parameter.HasDefaultValue ? parameter.DefaultValue : null)]);

    private static bool IsRequired(PropertyInfo property, ConstructorInfo constructor) =>
        property.IsDefined(typeof(EditorRequiredAttribute)) ||
        constructor.GetParameters().Any(parameter =>
            !parameter.HasDefaultValue && string.Equals(parameter.Name, property.Name, StringComparison.OrdinalIgnoreCase));

    private static string Default(object? value, object? other) => value switch
    {
        null or EventCallback => NO_DEFAULT,
        _ when IsGenericEventCallback(value.GetType()) => NO_DEFAULT,
        string text => Equals(text, other) ? $"\"{text}\"" : GENERATED,
        bool flag => flag ? "true" : "false",
        Enum member => member.ToString(),
        DateTime date when date == default => "default",
        DateTimeOffset date when date == default => "default",
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        IEnumerable items when !items.GetEnumerator().MoveNext() => "[]",
        _ => "new()"
    };

    private static bool IsGenericEventCallback(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(EventCallback<>);
}
