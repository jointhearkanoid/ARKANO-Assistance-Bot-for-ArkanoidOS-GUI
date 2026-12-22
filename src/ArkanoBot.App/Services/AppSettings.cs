using System.Text.Json;

namespace ArkanoBot.Services;

/// <summary>Preferencias de la GUI, guardadas en %LocalAppData%\ARKANO\GUI\settings.json.</summary>
public sealed class AppSettings
{
    private static readonly string FilePath = Path.Combine(AppInfo.DataFolder, "settings.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AppSettings Current { get; } = Load();

    /// <summary>Si ya se completó el asistente de bienvenida del primer inicio.</summary>
    public bool OnboardingCompleted { get; set; }

    /// <summary>System | Light | Dark</summary>
    public string Theme { get; set; } = "System";

    /// <summary>System (el de Windows) | es | en</summary>
    public string Language { get; set; } = L.Auto;

    /// <summary>Secciones, ajustes y herramientas usados recientemente (Panel de control).</summary>
    public List<RecentEntry> Recent { get; set; } = [];

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudo guardar la configuración", ex);
        }
    }

    private static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Configuración dañada; se usarán los valores predeterminados", ex);
        }
        return new AppSettings();
    }
}
