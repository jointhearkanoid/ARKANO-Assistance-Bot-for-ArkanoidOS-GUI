using System.Management.Automation;

namespace ArkanoBot.Models;

/// <summary>Lectura cómoda de las propiedades de los objetos que devuelve el bot.</summary>
public static class PSObjectExtensions
{
    public static object? Value(this PSObject obj, string name)
    {
        var value = obj.Properties[name]?.Value;
        return value is PSObject pso ? pso.BaseObject : value;
    }

    public static string Str(this PSObject obj, string name) => obj.Value(name)?.ToString() ?? string.Empty;

    public static bool Bool(this PSObject obj, string name) => obj.Value(name) is true;

    public static int Int(this PSObject obj, string name) =>
        obj.Value(name) is { } v && int.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), out var i) ? i : 0;

    public static double Double(this PSObject obj, string name) =>
        obj.Value(name) is { } v && double.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture),
            System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0;

    public static DateTime? Date(this PSObject obj, string name) => obj.Value(name) as DateTime?;
}
