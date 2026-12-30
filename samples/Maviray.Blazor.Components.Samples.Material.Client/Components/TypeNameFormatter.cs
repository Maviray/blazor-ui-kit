using System.Reflection;

namespace Maviray.Blazor.Components.Samples.Material.Client.Components;

/// <summary>
///     Writes a property's type as it is written in C#, such as <c>string?</c> or <c>EventCallback&lt;bool&gt;</c>.
/// </summary>
public static class TypeNameFormatter
{
    private static readonly Dictionary<Type, string> KEYWORDS = new()
    {
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(char)] = "char",
        [typeof(decimal)] = "decimal",
        [typeof(double)] = "double",
        [typeof(float)] = "float",
        [typeof(int)] = "int",
        [typeof(long)] = "long",
        [typeof(object)] = "object",
        [typeof(short)] = "short",
        [typeof(string)] = "string"
    };

    public static string Format(NullabilityInfo info)
    {
        if (Nullable.GetUnderlyingType(info.Type) is { } underlying)
        {
            return $"{Name(underlying, info)}?";
        }

        var name = Name(info.Type, info);

        // A value type parameter that is nullable is a Nullable<T>, handled above.
        return info.ReadState == NullabilityState.Nullable && !info.Type.IsValueType ? $"{name}?" : name;
    }

    private static string Name(Type type, NullabilityInfo info)
    {
        if (KEYWORDS.TryGetValue(type, out var keyword))
        {
            return keyword;
        }

        if (type.IsArray)
        {
            return $"{Format(info.ElementType!)}[]";
        }

        return type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", info.GenericTypeArguments.Select(Format))}>"
            : type.Name;
    }
}
