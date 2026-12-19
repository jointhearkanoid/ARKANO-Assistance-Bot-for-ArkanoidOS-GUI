using System.Collections;
using System.Management.Automation;

namespace ArkanoBot.Models;

/// <summary>Resultado de una acción del bot (equivale a New-ArkanoResult en PowerShell).</summary>
public sealed record BotResult(bool Success, string Message, bool RebootRequired, object? Data)
{
    public static BotResult Fail(string message) => new(false, message, false, null);

    public static BotResult FromPSObject(PSObject obj) => new(
        Success: obj.Properties["Success"]?.Value is true,
        Message: obj.Properties["Message"]?.Value?.ToString() ?? string.Empty,
        RebootRequired: obj.Properties["RebootRequired"]?.Value is true,
        Data: obj.Properties["Data"]?.Value is PSObject pso ? pso.BaseObject : obj.Properties["Data"]?.Value);

    /// <summary>URL para descarga manual (cuando un programa no tiene instalador directo).</summary>
    public string? ManualUrl => Data is Hashtable table && table["ManualUrl"] is { } url ? url.ToString() : null;
}
